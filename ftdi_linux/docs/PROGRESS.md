# FT4232H Linux bring-up progress

Last updated: 2026-08-27

## Environment

- Host: `gse@10.0.20.24`
- Workspace: `/home/gse/ftdi_linux`
- USB device: FT4232H, VID:PID `0403:6011`, serial `AD8B2NFN`
- MPSSE interfaces A and B are available to D2XX; interfaces C and D remain
  attached to the Linux `ftdi_sio` driver.
- FTDI D2XX Linux x86_64 1.4.35 is installed as
  `/usr/local/lib/libftd2xx.so.1.4.35`.
- The I2C part of LibMPSSE v0.6 was built for Linux x86_64 at
  `build/linux_x86_64/libMPSSE.so`.

## Software status

- `library/hw_bridge` now loads `ftd2xx.dll`/`libMPSSE.dll` on Windows and
  `libftd2xx.so`/`libMPSSE.so` on Linux.
- The FTDI C ABI uses explicit 32-bit FTDI integer types and explicit ctypes
  signatures so device handles work correctly on Linux x86_64.
- D2XX enumeration finds four FT4232H interfaces. LibMPSSE I2C enumeration
  finds the two MPSSE-capable interfaces A and B.
- The AD9522 configuration experiment is in
  `work/i2c/ad9522/config_ad9522_1500m_125m_stp.py`.

## AD9522-4 I2C result

- FT4232H channel A (`--port 0`) communicates with I2C address `0x58` at
  100 kHz.
- Register `0x003`, the read-only Part ID, returned `0xE1` ten consecutive
  times. This identifies the device as AD9522-4 and confirms stable readback.
- The complete configuration table was written and the selected configuration
  registers read back with the expected new values.
- Manual VCO calibration and software SYNC transactions were issued.
- Final status register `0x01F` read `0x0E`:
  - `DLD=0`
  - `REF1_OK=1`
  - `REF2_OK=1`
  - `VCO_OK=1`
  - `VCO_CAL_DONE=0`, using the current script's status-bit decoding

## Current conclusion

The Linux FT4232H/D2XX/LibMPSSE/hw_bridge I2C path is working, and the target
device is confirmed to be AD9522-4. The board currently has no reference-clock
output and the PLL digital-lock indication is not asserted. Further work should
focus on the AD9522 hardware and clock configuration rather than USB/I2C
transport: `/PD`, the 10 MHz reference input, PLL divider settings, VCO
calibration timing, output enable/configuration, and confirmation of the status
bit definitions against the AD9522-4 data sheet.

## Reproduction command

```bash
cd /home/gse/ftdi_linux/work/i2c/ad9522
PYTHONPATH=/home/gse/ftdi_linux/library/hw_bridge \
LD_LIBRARY_PATH=/home/gse/ftdi_linux/build/linux_x86_64:/usr/local/lib \
python3 config_ad9522_1500m_125m_stp.py --no-manual-pins
```

For the next hardware test, omit `--no-manual-pins` if `/PD` must be operated
manually before configuration.
