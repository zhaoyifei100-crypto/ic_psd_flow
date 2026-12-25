"""Command line entry point for AVES register operations."""
import argparse
from contextlib import ExitStack
from pathlib import Path
from xml.etree.ElementTree import ParseError

from .device import Device, Mock
from .script import parse, run


class FtdiBus:
    """Translate the shared bus API to PyFtdi transfers."""

    def __init__(self, controller):
        """Wrap a configured I2C controller."""
        self.controller = controller

    def exchange(self, address: int, data: bytes, count: int = 0) -> bytes:
        """Use write for output-only transactions and exchange for repeated starts."""
        if count:
            return bytes(self.controller.exchange(address, data, count))
        self.controller.write(address, data)
        return b""


def main() -> None:
    """Parse CLI options and execute a single operation."""
    parser = argparse.ArgumentParser(prog="aves")
    parser.add_argument("--xml", type=Path)
    parser.add_argument("--interface")
    parser.add_argument("--ftdi", action="store_true")
    parser.add_argument("--serial")
    parser.add_argument("--channel", type=int, choices=[1, 2], default=1)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("list", "dump", "scan"):
        commands.add_parser(name)
    for name in ("read", "write"):
        cmd = commands.add_parser(name)
        cmd.add_argument("field")
        if name == "write":
            cmd.add_argument("value", type=lambda s: int(s, 0))
    script = commands.add_parser("script")
    script.add_argument("path", type=Path)
    script.add_argument("--section")
    script.add_argument("--dry-run", action="store_true")
    args = parser.parse_args()
    try:
        with ExitStack() as stack:
            _execute(args, stack)
    except (ValueError, OSError, ParseError, RuntimeError) as exc:
        parser.error(str(exc))


def _execute(args, stack):
    cmd = args.command
    width = 2
    if cmd == "script":
        if args.ftdi and not args.dry_run and not args.section:
            raise ValueError("hardware execution requires --section")
        ops = parse(args.path, args.section, args.dry_run)
        if args.dry_run:
            return run(ops, None)
    elif cmd != "scan":
        if not args.xml:
            raise ValueError("--xml required")
        device = Device(args.xml)
        if args.interface and args.interface not in device.interfaces:
            raise ValueError(f"unknown interface {args.interface}")
        fields = [f for f in device.fields if not args.interface or f.interface == args.interface]
        if cmd == "list":
            print(device.name, device.caption, len(device.interfaces), "interfaces",
                  len(device.fields), "fields", sum(len(f.labels) for f in device.fields), "indexval")
            for name, (slave, size) in device.interfaces.items():
                print(f"{name} address=0x{slave << 1:02X} raddr_wordsize={size * 8}")
            if args.interface:
                for f in fields:
                    masks = ",".join(hex(m) for m in f.masks.values())
                    shifts = ",".join(str(s) for s in f.shifts.values())
                    print(f"{f.name} address={f.address} mask={masks} shift={shifts} size={f.size}")
            return
        if cmd in ("read", "write"):
            field = device.resolve(args.field, args.interface)
            width = field.width
    if args.ftdi:
        from pyftdi.i2c import I2cController
        controller = I2cController()
        stack.callback(controller.terminate)
        serial = f":{args.serial}" if args.serial else ""
        controller.configure(f"ftdi://0x0403:0x6011{serial}/{args.channel}", frequency=100000)
        bus = FtdiBus(controller)
    else:
        bus = Mock(width)
    if cmd == "script":
        run(ops, bus)
    elif cmd == "scan":
        if not args.ftdi:
            raise ValueError("scan requires --ftdi")
        for address in range(8, 120):
            if controller.poll(address):
                print(hex(address))
    elif cmd == "dump":
        for f in fields:
            if isinstance(bus, Mock):
                bus.width = f.width
            print(f.interface, f.name, hex(f.read(bus)))
    else:
        if cmd == "write":
            field.write(bus, args.value)
        print(hex(field.read(bus)))


if __name__ == "__main__":
    main()
