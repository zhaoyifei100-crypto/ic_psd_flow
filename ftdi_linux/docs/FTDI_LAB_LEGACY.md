# FT4232H Linux I2C/SPI Lab

Linux workspace for controlling FT4232H MPSSE channels through FTDI D2XX. The
current preferred implementation is the project-owned `libftdi_bridge.so`,
which presents one small C ABI for I2C, four-wire SPI, and three-wire SPI and
keeps protocol timing out of the Python device-configuration code.

## Current hardware

- Host: `gse@10.0.20.24`
- FTDI: FT4232H, VID:PID `0403:6011`, serial `AD8B2NFN`
- MPSSE interfaces: Channel A and Channel B
- Channel A was used for AD9522-4 I2C at address `0x58`
- Channel B is used for AD9144 SPI

Channel B SPI mapping:

| FT4232H | Four-wire SPI | Three-wire SPI |
|---|---|---|
| BDBUS0 | SCLK | SCLK |
| BDBUS1 | MOSI | SDIO output |
| BDBUS2 | MISO | SDIO input |
| BDBUS3 | CSB | CSB |

For three-wire operation, BDBUS1 and BDBUS2 connect to the same SDIO net. A
series resistor on BDBUS1 is recommended instead of a zero-ohm short.

## Repository layout

- `src/ftdi_bridge/`: preferred unified C/D2XX implementation, Python wrapper,
  and hardware tests.
- `build/linux_x86_64/libftdi_bridge.so`: validated shared-library build.
- `library/hw_bridge/`: original Python bridge, adapted for Windows DLLs and
  Linux shared objects.
- `library/libMPSSE_0.6_source/`: FTDI LibMPSSE v0.6 reference source with the
  Linux compatibility and `SPI_ReadWrite` command-length fixes.
- `library/d2xx_1.4.35/`: FTDI Linux x86_64 D2XX release files.
- `library/pyftdi/`: PyFtdi source reference.
- `work/i2c/`: AD9522 and I2C experiments.
- `work/spi/`: LibMPSSE and AD9144 SPI experiments.
- `docs/PROGRESS.md`: earlier AD9522 bring-up record.

## Unified C bridge

Build and run the C AD9144 test:

```bash
cd /home/gse/ftdi_linux/src/ftdi_bridge
make clean
make
./build/test_ad9144
```

Public C API:

```text
ftdi_bridge_open_index
ftdi_bridge_close
ftdi_bridge_error_string

ftdi_bridge_config_i2c
ftdi_i2c_write
ftdi_i2c_write_read

ftdi_bridge_config_spi
ftdi_spi_write
ftdi_spi_transfer4
ftdi_spi3_write_read
```

The C layer directly controls `libftd2xx.so` and implements MPSSE setup, clock
configuration, GPIO direction, chip select, three-wire turnaround, I2C
START/STOP, repeated START, and ACK/NACK handling.

## Python usage

Set the wrapper and shared-library paths:

```bash
export PYTHONPATH=/home/gse/ftdi_linux/src/ftdi_bridge/python
export FTDI_BRIDGE_LIBRARY=/home/gse/ftdi_linux/build/linux_x86_64/libftdi_bridge.so
```

AD9144 three-wire register access:

```python
from ftdi_bridge import FtdiBridge

with FtdiBridge(index=1) as dev:
    dev.configure_spi(clock_hz=1_000_000, mode=0, chip_select=3)

    # Select AD9144 three-wire mode.
    dev.spi_write([0x00, 0x00, 0xA5])
    dev.spi_write([0x00, 0x00, 0x24])

    address = 0x004
    command = [0x80 | ((address >> 8) & 0x7F), address & 0xFF]
    product_id_low = dev.spi3_write_read(command, 1)[0]
```

I2C register access:

```python
from ftdi_bridge import FtdiBridge

with FtdiBridge(index=0) as dev:
    dev.configure_i2c(clock_hz=100_000)
    part_id = dev.i2c_write_read(
        slave_address=0x58,
        write_data=[0x00, 0x03],
        read_length=1,
    )[0]
```

## Verified results

### AD9144 three-wire SPI

The C executable and Python wrapper both pass through the new unified library:

```text
reg 0x003 = 0x04
reg 0x004 = 0x44
reg 0x005 = 0x91
reg 0x006 = 0x08
product_id = 0x9144
PASS
```

This verifies:

```text
Python or C application
  -> libftdi_bridge.so
  -> libftd2xx.so
  -> FT4232H Channel B
  -> AD9144
```

### AD9522-4 I2C

The earlier `hw_bridge` plus LibMPSSE path repeatedly read register `0x003` as
`0xE1`, confirming AD9522-4. Configuration writes and readback worked, but the
board did not assert PLL digital lock (`0x01F = 0x0E`) and produced no expected
reference output. The new `libftdi_bridge.so` I2C API is implemented and builds
cleanly; it still needs a hardware regression when the AD9522 I2C wiring is
connected again.

## LibMPSSE reference fixes

Two issues were found in the old FTDI v0.6 source:

1. `ftdi_mid.c` used an undefined `byte` type. It was replaced with `size_t`.
2. Byte-mode `SPI_ReadWrite()` initialized a three-byte MPSSE command but sent
   `sizeof(cmdBuffer)` (10 bytes). Sending exactly three command bytes fixed
   AD9144 four-wire readback.

LibMPSSE remains available as a reference and comparison implementation. New
application work should use `src/ftdi_bridge` so Windows/Linux behavior can be
kept behind one project-owned C ABI.

## Manual `ftdi_sio` unbind (D2XX device busy fix)

After a device re-enumeration (unplug/replug or reboot), the kernel `ftdi_sio`
driver claims all four FT4232H interfaces and exposes `/dev/ttyUSB0-3`. D2XX then
fails to open the device with `ftdi_bridge_open_index: -1003 (FT_DEVICE_NOT_OPENED)`.

Unbind the two MPSSE interfaces (A/B) from `ftdi_sio` so D2XX can open them,
while keeping C/D on the serial driver:

```bash
# Verify the device first (adjust the 1-8 prefix to match your bus).
ls /sys/bus/usb/drivers/ftdi_sio/ | grep 1-8

# Unbind Channel B and Channel A.
echo "1-8:1.0" | sudo tee /sys/bus/usb/drivers/ftdi_sio/unbind
echo "1-8:1.1" | sudo tee /sys/bus/usb/drivers/ftdi_sio/unbind

# Confirm only C/D (1-8:1.2, 1-8:1.3) remain bound and /dev/ttyUSB2/3 are left.
ls /sys/bus/usb/drivers/ftdi_sio/ | grep 1-8
ls /dev/ttyUSB*
```

This fix is transient — `ftdi_sio` reclaims A/B on the next re-enumeration. For a
persistent fix, blacklist the module (only FTDI device on this host):

```text
# /etc/modprobe.d/ftdi-d2xx.conf
blacklist ftdi_sio
```
