#!/usr/bin/env python3
"""Python call example for the C ftdi_bridge AD9144 3-wire API."""

from ftdi_bridge import FtdiBridge


def write_reg(bridge, address, value):
    bridge.spi_write([(address >> 8) & 0x7F, address & 0xFF, value])


def read_reg(bridge, address):
    command = [0x80 | ((address >> 8) & 0x7F), address & 0xFF]
    return bridge.spi3_write_read(command, 1)[0]


with FtdiBridge(index=1) as bridge:
    bridge.configure_spi(clock_hz=1_000_000, mode=0, chip_select=3)
    write_reg(bridge, 0x000, 0xA5)
    write_reg(bridge, 0x000, 0x24)
    values = [read_reg(bridge, address) for address in range(0x003, 0x007)]

product_id = (values[2] << 8) | values[1]
print("ID registers:", " ".join(f"{value:02X}" for value in values))
print(f"product_id=0x{product_id:04X}")
if values[0] != 0x04 or product_id != 0x9144:
    raise SystemExit("FAIL: AD9144 identity mismatch")
print("PASS: Python -> libftdi_bridge.so -> D2XX -> AD9144")
