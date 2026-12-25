#!/usr/bin/env python3
"""Enable AD9144 4-wire SPI and read its identification registers via FT4232H."""

import argparse
import ctypes
import time


FT_OK = 0
SPI_CONFIG_OPTION_CS_ACTIVELOW = 0x20
SPI_TRANSFER_OPTIONS_CHIPSELECT_ENABLE = 0x02
SPI_TRANSFER_OPTIONS_CHIPSELECT_DISABLE = 0x04
SPI_TRANSFER_OPTIONS = (
    SPI_TRANSFER_OPTIONS_CHIPSELECT_ENABLE
    | SPI_TRANSFER_OPTIONS_CHIPSELECT_DISABLE
)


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


class AD9144FtdiSpi:
    def __init__(self, library: str, channel: int, clock: int, mode: int, verbose: bool):
        self.lib = ctypes.CDLL(library)
        self.handle = ctypes.c_void_p()
        self.opened = False
        self._declare_api()
        self.lib.Init_libMPSSE()

        count = ctypes.c_uint32()
        check(self.lib.SPI_GetNumChannels(ctypes.byref(count)), "SPI_GetNumChannels")
        print(f"SPI MPSSE channels: {count.value}")
        if channel >= count.value:
            raise RuntimeError(f"channel {channel} is unavailable")

        check(
            self.lib.SPI_OpenChannel(channel, ctypes.byref(self.handle)),
            "SPI_OpenChannel",
        )
        self.opened = True

        # Mode 0, DBUS3 active-low CS. DBUS0/1/3 are outputs; DBUS2 is input.
        config = ChannelConfig(
            ClockRate=clock,
            LatencyTimer=1,
            configOptions=SPI_CONFIG_OPTION_CS_ACTIVELOW | mode,
            Pin=0x0000080B,
            reserved=0,
        )
        check(self.lib.SPI_InitChannel(self.handle, ctypes.byref(config)), "SPI_InitChannel")
        print(
            f"channel={channel} mode={mode} clock={clock}Hz "
            "SCLK=DBUS0 MOSI=DBUS1 MISO=DBUS2 CSB=DBUS3"
        )
        self.verbose = verbose

    def _declare_api(self) -> None:
        byte_p = ctypes.POINTER(ctypes.c_uint8)
        u32_p = ctypes.POINTER(ctypes.c_uint32)
        self.lib.SPI_GetNumChannels.argtypes = [u32_p]
        self.lib.SPI_GetNumChannels.restype = ctypes.c_uint32
        self.lib.SPI_OpenChannel.argtypes = [ctypes.c_uint32, ctypes.POINTER(ctypes.c_void_p)]
        self.lib.SPI_OpenChannel.restype = ctypes.c_uint32
        self.lib.SPI_InitChannel.argtypes = [ctypes.c_void_p, ctypes.POINTER(ChannelConfig)]
        self.lib.SPI_InitChannel.restype = ctypes.c_uint32
        self.lib.SPI_Write.argtypes = [
            ctypes.c_void_p, byte_p, ctypes.c_uint32, u32_p, ctypes.c_uint32
        ]
        self.lib.SPI_Write.restype = ctypes.c_uint32
        self.lib.SPI_ReadWrite.argtypes = [
            ctypes.c_void_p, byte_p, byte_p, ctypes.c_uint32, u32_p, ctypes.c_uint32
        ]
        self.lib.SPI_ReadWrite.restype = ctypes.c_uint32
        self.lib.SPI_CloseChannel.argtypes = [ctypes.c_void_p]
        self.lib.SPI_CloseChannel.restype = ctypes.c_uint32

    def write_reg(self, address: int, value: int) -> None:
        tx_data = bytes([(address >> 8) & 0x7F, address & 0xFF, value & 0xFF])
        tx = (ctypes.c_uint8 * 3).from_buffer_copy(tx_data)
        transferred = ctypes.c_uint32()
        check(
            self.lib.SPI_Write(
                self.handle, tx, 3, ctypes.byref(transferred), SPI_TRANSFER_OPTIONS
            ),
            f"SPI_Write(0x{address:03X})",
        )
        if transferred.value != 3:
            raise RuntimeError(f"short SPI write: {transferred.value}/3")
        time.sleep(0.001)

    def read_reg(self, address: int) -> int:
        tx_data = bytes([0x80 | ((address >> 8) & 0x7F), address & 0xFF, 0x00])
        tx = (ctypes.c_uint8 * 3).from_buffer_copy(tx_data)
        rx = (ctypes.c_uint8 * 3)()
        transferred = ctypes.c_uint32()
        check(
            self.lib.SPI_ReadWrite(
                self.handle,
                rx,
                tx,
                3,
                ctypes.byref(transferred),
                SPI_TRANSFER_OPTIONS,
            ),
            f"SPI_ReadWrite(0x{address:03X})",
        )
        if transferred.value != 3:
            raise RuntimeError(f"short SPI transfer: {transferred.value}/3")
        time.sleep(0.001)
        if self.verbose:
            print(
                f"read 0x{address:03X}: TX={tx_data.hex(' ').upper()} "
                f"RX={bytes(rx).hex(' ').upper()}"
            )
        return int(rx[2])

    def enable_four_wire(self) -> None:
        # Same sequence as fpga_pcb/fpga_1g/ad9144_spi.py.
        self.write_reg(0x000, 0xCD)
        self.write_reg(0x000, 0x3C)

    def close(self) -> None:
        if self.opened:
            self.lib.SPI_CloseChannel(self.handle)
            self.opened = False
        self.lib.Cleanup_libMPSSE()


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--library",
        default="/home/gse/ftdi_linux/build/linux_x86_64/libMPSSE_spi.so",
    )
    parser.add_argument("--channel", type=int, default=1)
    parser.add_argument("--clock", type=int, default=1_000_000)
    parser.add_argument("--mode", type=int, choices=range(4), default=0)
    parser.add_argument("--verbose", action="store_true")
    args = parser.parse_args()

    spi = AD9144FtdiSpi(
        args.library, args.channel, args.clock, args.mode, args.verbose
    )
    try:
        print("Enabling AD9144 4-wire SPI: reg 0x000 <= 0xCD, then 0x3C")
        spi.enable_four_wire()

        values = {address: spi.read_reg(address) for address in range(0x003, 0x007)}
        product_id = (values[0x005] << 8) | values[0x004]
        product_grade = values[0x006] >> 4
        device_revision = values[0x006] & 0x0F

        for address, value in values.items():
            print(f"reg 0x{address:03X} = 0x{value:02X}")
        print(f"chip_type=0x{values[0x003]:02X}")
        print(f"product_id=0x{product_id:04X} (expected 0x9144)")
        print(f"product_grade=0x{product_grade:X}")
        print(f"device_revision=0x{device_revision:X}")

        if product_id != 0x9144:
            print("FAIL: AD9144 product ID did not match")
            return 1
        print("PASS: AD9144 product ID matched")
        return 0
    finally:
        spi.close()


if __name__ == "__main__":
    raise SystemExit(main())
