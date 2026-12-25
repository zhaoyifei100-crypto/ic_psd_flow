# ftdi_bridge

Small C ABI library that drives FTDI MPSSE channels directly through D2XX.
The first milestone provides common channel setup plus 4-wire and 3-wire SPI.

## Build and validate

```bash
make
make test
```

The AD9144 test opens FT4232H interface B (D2XX index 1), configures Mode 0 at
1 MHz with BDBUS3 as active-low CS, selects AD9144 3-wire operation, and reads
registers `0x003` through `0x006`.

## Python wrapper

```bash
PYTHONPATH=python \
FTDI_BRIDGE_LIBRARY=$PWD/build/libftdi_bridge.so \
python3 tests/test_ad9144_python.py
```

The public wrapper exposes `configure_i2c`, `i2c_write`, `i2c_write_read`,
`configure_spi`, `spi_write`, `spi_transfer4`, and `spi3_write_read`.

## Pin mapping

- BDBUS0: SCLK
- BDBUS1: MOSI / three-wire SDIO output
- BDBUS2: MISO / three-wire SDIO input
- BDBUS3: active-low CS

For 3-wire operation, BDBUS1 and BDBUS2 connect to the same target SDIO net.
A series resistor on BDBUS1 is recommended.
