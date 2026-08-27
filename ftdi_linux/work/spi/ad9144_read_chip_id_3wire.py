#!/usr/bin/env python3
"""Read AD9144 ID over 3-wire SPI with FT4232H DBUS1/DBUS2 tied."""

import argparse
import ctypes
import time

from ad9144_read_chip_id import AD9144FtdiSpi, check


MPSSE_SET_BITS_LOW = 0x80
MPSSE_DATA_OUT_BYTES_NEG_EDGE_MSB = 0x11
MPSSE_DATA_IN_BYTES_POS_EDGE_MSB = 0x20
MPSSE_SEND_IMMEDIATE = 0x87


class AD9144ThreeWire:
    def __init__(self, base: AD9144FtdiSpi, d2xx_library: str):
        self.base = base
        self.d2xx = ctypes.CDLL(d2xx_library)
        byte_p = ctypes.POINTER(ctypes.c_uint8)
        u32_p = ctypes.POINTER(ctypes.c_uint32)
        self.d2xx.FT_Write.argtypes = [
            ctypes.c_void_p, byte_p, ctypes.c_uint32, u32_p
        ]
        self.d2xx.FT_Write.restype = ctypes.c_uint32
        self.d2xx.FT_Read.argtypes = [
            ctypes.c_void_p, byte_p, ctypes.c_uint32, u32_p
        ]
        self.d2xx.FT_Read.restype = ctypes.c_uint32
        self.d2xx.FT_GetQueueStatus.argtypes = [ctypes.c_void_p, u32_p]
        self.d2xx.FT_GetQueueStatus.restype = ctypes.c_uint32

    def _write_mpsse(self, command: bytes) -> None:
        buffer = (ctypes.c_uint8 * len(command)).from_buffer_copy(command)
        transferred = ctypes.c_uint32()
        check(
            self.d2xx.FT_Write(
                self.base.handle, buffer, len(command), ctypes.byref(transferred)
            ),
            "FT_Write(MPSSE)",
        )
        if transferred.value != len(command):
            raise RuntimeError(f"short MPSSE write: {transferred.value}/{len(command)}")

    def _read_byte(self) -> int:
        deadline = time.monotonic() + 1.0
        queued = ctypes.c_uint32()
        while time.monotonic() < deadline:
            check(
                self.d2xx.FT_GetQueueStatus(
                    self.base.handle, ctypes.byref(queued)
                ),
                "FT_GetQueueStatus",
            )
            if queued.value:
                break
            time.sleep(0.001)
        if queued.value < 1:
            raise RuntimeError("timeout waiting for 3-wire SPI read data")

        value = (ctypes.c_uint8 * 1)()
        transferred = ctypes.c_uint32()
        check(
            self.d2xx.FT_Read(
                self.base.handle, value, 1, ctypes.byref(transferred)
            ),
            "FT_Read(MPSSE)",
        )
        if transferred.value != 1:
            raise RuntimeError(f"short MPSSE read: {transferred.value}/1")
        return int(value[0])

    def enable_three_wire(self) -> None:
        # 0xA5 mirrors SoftReset and AddrInc, with SdoActive cleared.
        # 0x24 deasserts reset, keeps AddrInc, and keeps dedicated SDO inactive.
        self.base.write_reg(0x000, 0xA5)
        self.base.write_reg(0x000, 0x24)

    def read_reg(self, address: int) -> int:
        instruction_hi = 0x80 | ((address >> 8) & 0x7F)
        instruction_lo = address & 0xFF

        # CS low, CLK/MOSI/CS outputs; clock out the 16-bit instruction.
        # Then release MOSI (DBUS1), sample the tied SDIO through MISO
        # (DBUS2), and finally raise CS. One FT_Write keeps turnaround tight.
        command = bytes(
            [
                MPSSE_SET_BITS_LOW,
                0x00,
                0x0B,
                MPSSE_DATA_OUT_BYTES_NEG_EDGE_MSB,
                0x01,
                0x00,
                instruction_hi,
                instruction_lo,
                MPSSE_SET_BITS_LOW,
                0x00,
                0x09,
                MPSSE_DATA_IN_BYTES_POS_EDGE_MSB,
                0x00,
                0x00,
                MPSSE_SEND_IMMEDIATE,
            ]
        )
        self._write_mpsse(command)
        value = self._read_byte()
        self._write_mpsse(bytes([MPSSE_SET_BITS_LOW, 0x08, 0x09]))
        time.sleep(0.001)
        return value


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--library",
        default="/home/gse/ftdi_linux/build/linux_x86_64/libMPSSE_spi.so",
    )
    parser.add_argument("--d2xx-library", default="libftd2xx.so")
    parser.add_argument("--channel", type=int, default=1)
    parser.add_argument("--clock", type=int, default=1_000_000)
    args = parser.parse_args()

    base = AD9144FtdiSpi(args.library, args.channel, args.clock, 0, False)
    spi = AD9144ThreeWire(base, args.d2xx_library)
    try:
        print("Selecting AD9144 3-wire SPI: reg 0x000 <= 0xA5, then 0x24")
        spi.enable_three_wire()
        values = {address: spi.read_reg(address) for address in range(0x003, 0x007)}
        product_id = (values[0x005] << 8) | values[0x004]
        for address, value in values.items():
            print(f"reg 0x{address:03X} = 0x{value:02X}")
        print(f"chip_type=0x{values[0x003]:02X}")
        print(f"product_id=0x{product_id:04X} (expected 0x9144)")
        print(f"product_grade=0x{values[0x006] >> 4:X}")
        print(f"device_revision=0x{values[0x006] & 0x0F:X}")
        if product_id != 0x9144:
            print("FAIL: AD9144 product ID did not match in 3-wire mode")
            return 1
        print("PASS: AD9144 product ID matched in 3-wire mode")
        return 0
    finally:
        base.close()


if __name__ == "__main__":
    raise SystemExit(main())
