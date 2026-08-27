import argparse
import sys
import time

sys.path.insert(0, r"hw_bridge")

from hw_bridge import create_device


PORT = 0
I2C_ADDR = 0x58
CLOCK_RATE = 100000

# Generated from config_125.stp.
# Frequency plan: 10 MHz REFIN, 1500 MHz VCO, VCO divide-by-2,
# channel divider 0 divide-by-6, OUT0/OUT1 = 125 MHz LVDS.
REG_CONFIG = {
    0x000: 0x00,
    0x004: 0x00,
    0x005: 0x00,
    0x006: 0x00,
    0x010: 0x7C,
    0x011: 0x01,
    0x012: 0x00,
    0x013: 0x06,
    0x014: 0x09,
    0x015: 0x00,
    0x016: 0x05,
    0x017: 0x00,
    0x018: 0x06,
    0x019: 0x00,
    0x01A: 0x00,
    0x01B: 0x00,
    0x01C: 0x01,
    0x01D: 0x80,
    0x01E: 0x00,
    0x020: 0x00,
    0x0F0: 0x62,
    0x0F1: 0x62,
    0x0F2: 0x62,
    0x0F3: 0x62,
    0x0F4: 0x62,
    0x0F5: 0x62,
    0x0F6: 0x62,
    0x0F7: 0x62,
    0x0F8: 0x62,
    0x0F9: 0x62,
    0x0FA: 0x62,
    0x0FB: 0x62,
    0x0FC: 0x00,
    0x0FD: 0x00,
    0x0FE: 0x00,
    0x190: 0x22,
    0x191: 0x40,  # Override STP: ignore the external SYNC pin, which is NC.
    0x192: 0x00,
    0x193: 0x33,
    0x194: 0x00,
    0x195: 0x04,
    0x196: 0x11,
    0x197: 0x00,
    0x198: 0x04,
    0x199: 0x00,
    0x19A: 0x00,
    0x19B: 0x04,
    0x19C: 0x00,
    0x1E0: 0x00,
    0x1E1: 0x02,
    0x230: 0x00,
    0x231: 0x00,
}

READBACK_REGS = [
    0x010,
    0x011,
    0x012,
    0x013,
    0x014,
    0x015,
    0x016,
    0x017,
    0x018,
    0x019,
    0x01A,
    0x01B,
    0x01C,
    0x01D,
    0x01E,
    0x01F,
    0x0F0,
    0x0F1,
    0x0F2,
    0x190,
    0x191,
    0x192,
    0x193,
    0x194,
    0x195,
    0x196,
    0x197,
    0x198,
    0x199,
    0x19A,
    0x19B,
    0x1E0,
    0x1E1,
    0x230,
    0x232,
]


def reg_hi(reg: int) -> int:
    return (reg >> 8) & 0xFF


def reg_lo(reg: int) -> int:
    return reg & 0xFF


def read_reg(dev, reg: int) -> int:
    return dev.read_reg(reg_hi(reg), reg_lo(reg))


def write_reg(dev, reg: int, value: int) -> None:
    dev.write_reg(reg_hi(reg), reg_lo(reg), value & 0xFF)


def io_update(dev) -> None:
    write_reg(dev, 0x232, 0x01)
    time.sleep(0.05)


def wait_for_manual_pin_step(message: str, enabled: bool) -> None:
    if enabled:
        input(f"\nACTION: {message}\nPress Enter after done...")


def dump(dev, title: str) -> None:
    print(title)
    for reg in READBACK_REGS:
        print(f"  0x{reg:03X}: 0x{read_reg(dev, reg):02X}")


def print_status(status: int) -> None:
    print(
        "Status 0x01F: "
        f"DLD={(status >> 0) & 1} "
        f"REF1_OK={(status >> 1) & 1} "
        f"REF2_OK={(status >> 2) & 1} "
        f"VCO_OK={(status >> 3) & 1} "
        f"VCO_CAL_DONE={(status >> 6) & 1}"
    )


def run_vco_calibration(dev, timeout_s: float) -> int:
    base_018 = REG_CONFIG[0x018]
    print("Running manual VCO calibration...")
    write_reg(dev, 0x018, base_018 & 0xFE)
    io_update(dev)
    write_reg(dev, 0x018, base_018 | 0x01)
    io_update(dev)

    deadline = time.time() + timeout_s
    status = read_reg(dev, 0x01F)
    while time.time() < deadline:
        status = read_reg(dev, 0x01F)
        if status & 0x40:
            break
        time.sleep(0.1)
    return status


def soft_sync(dev) -> None:
    base_230 = read_reg(dev, 0x230) & 0xFE
    print("Issuing AD9522 soft-SYNC via 0x230[0] 1 -> 0...")
    write_reg(dev, 0x230, base_230 | 0x01)
    io_update(dev)
    time.sleep(0.05)
    write_reg(dev, 0x230, base_230)
    io_update(dev)


def main() -> int:
    parser = argparse.ArgumentParser(
        description=(
            "Configure AD9522 for a 1500 MHz VCO and 125 MHz LVDS OUT0/OUT1 "
            "using the config_125.stp register set."
        )
    )
    parser.add_argument("--port", type=int, default=PORT)
    parser.add_argument("--addr", type=lambda value: int(value, 0), default=I2C_ADDR)
    parser.add_argument("--clock-rate", type=int, default=CLOCK_RATE)
    parser.add_argument("--cal-timeout", type=float, default=5.0)
    parser.add_argument("--no-vco-cal", action="store_true")
    parser.add_argument("--no-soft-sync", action="store_true")
    parser.add_argument(
        "--manual-pins",
        action=argparse.BooleanOptionalAction,
        default=True,
        help="Pause for manual /PD operation. Enabled by default.",
    )
    args = parser.parse_args()

    dev = create_device(
        "ftdi", i2c_port=args.port, chip_addr=args.addr, clock_rate=args.clock_rate
    )
    dev.open()
    try:
        wait_for_manual_pin_step(
            "Set /PD high or pulse /PD low -> high, then keep /PD high.",
            args.manual_pins,
        )

        dump(dev, "Before:")
        print("Writing config_125.stp registers...")
        for reg, value in sorted(REG_CONFIG.items()):
            write_reg(dev, reg, value)
        io_update(dev)

        status = read_reg(dev, 0x01F)
        if not args.no_vco_cal:
            status = run_vco_calibration(dev, args.cal_timeout)

        if not args.no_soft_sync:
            soft_sync(dev)
            status = read_reg(dev, 0x01F)

        dump(dev, "After:")
        print_status(status)
        if (status & 0x40) == 0:
            print("WARN: VCO calibration did not finish before timeout.")
        if (status & 0x01) == 0:
            print("WARN: PLL digital lock detect is not asserted.")
        return 0
    finally:
        dev.close()


if __name__ == "__main__":
    raise SystemExit(main())
