#!/usr/bin/env python3
"""Send a short 4-wire SPI test pattern through FTDI LibMPSSE."""

import argparse
import ctypes


FT_OK = 0
SPI_CONFIG_OPTION_CS_ACTIVELOW = 0x20
SPI_TRANSFER_OPTIONS_CHIPSELECT_ENABLE = 0x02
SPI_TRANSFER_OPTIONS_CHIPSELECT_DISABLE = 0x04


class ChannelConfig(ctypes.Structure):
    _fields_ = [
        ("ClockRate", ctypes.c_uint32),
        ("LatencyTimer", ctypes.c_uint8),
        ("configOptions", ctypes.c_uint32),
        ("Pin", ctypes.c_uint32),
        ("reserved", ctypes.c_uint16),
    ]


def check(status: int, operation: str) -> None:
    if status != FT_OK:
        raise RuntimeError(f"{operation} failed with FT_STATUS={status}")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--library", default="libMPSSE.so")
    parser.add_argument("--channel", type=int, default=1)
    parser.add_argument("--clock", type=int, default=1_000_000)
    parser.add_argument("data", nargs="*", default=["DE", "AD", "BE", "EF"])
    args = parser.parse_args()

    payload = bytes(int(value, 16) for value in args.data)
    lib = ctypes.CDLL(args.library)
    u32_p = ctypes.POINTER(ctypes.c_uint32)

    lib.SPI_GetNumChannels.argtypes = [u32_p]
    lib.SPI_GetNumChannels.restype = ctypes.c_uint32
    lib.SPI_OpenChannel.argtypes = [ctypes.c_uint32, ctypes.POINTER(ctypes.c_void_p)]
    lib.SPI_OpenChannel.restype = ctypes.c_uint32
    lib.SPI_InitChannel.argtypes = [ctypes.c_void_p, ctypes.POINTER(ChannelConfig)]
    lib.SPI_InitChannel.restype = ctypes.c_uint32
    lib.SPI_Write.argtypes = [
        ctypes.c_void_p,
        ctypes.POINTER(ctypes.c_uint8),
        ctypes.c_uint32,
        u32_p,
        ctypes.c_uint32,
    ]
    lib.SPI_Write.restype = ctypes.c_uint32
    lib.SPI_CloseChannel.argtypes = [ctypes.c_void_p]
    lib.SPI_CloseChannel.restype = ctypes.c_uint32

    lib.Init_libMPSSE()
    handle = ctypes.c_void_p()
    opened = False
    try:
        count = ctypes.c_uint32()
        check(lib.SPI_GetNumChannels(ctypes.byref(count)), "SPI_GetNumChannels")
        print(f"SPI MPSSE channels: {count.value}")
        if args.channel >= count.value:
            raise RuntimeError(f"channel {args.channel} is unavailable")

        check(lib.SPI_OpenChannel(args.channel, ctypes.byref(handle)), "SPI_OpenChannel")
        opened = True

        # Mode 0, DBUS3 active-low CS. Initial DBUS directions are CLK/MOSI/CS
        # outputs and MISO input; CS starts high (inactive).
        config = ChannelConfig(
            ClockRate=args.clock,
            LatencyTimer=1,
            configOptions=SPI_CONFIG_OPTION_CS_ACTIVELOW,
            Pin=0x0000080B,
            reserved=0,
        )
        check(lib.SPI_InitChannel(handle, ctypes.byref(config)), "SPI_InitChannel")

        tx = (ctypes.c_uint8 * len(payload)).from_buffer_copy(payload)
        transferred = ctypes.c_uint32()
        options = (
            SPI_TRANSFER_OPTIONS_CHIPSELECT_ENABLE
            | SPI_TRANSFER_OPTIONS_CHIPSELECT_DISABLE
        )
        check(
            lib.SPI_Write(
                handle, tx, len(payload), ctypes.byref(transferred), options
            ),
            "SPI_Write",
        )
        print(
            f"channel={args.channel} mode=0 clock={args.clock}Hz "
            f"CS=DBUS3(active-low) TX={payload.hex(' ').upper()} "
            f"transferred={transferred.value}"
        )
    finally:
        if opened:
            lib.SPI_CloseChannel(handle)
        lib.Cleanup_libMPSSE()


if __name__ == "__main__":
    main()
