"""Command-line interface for the Linux FTDI JTAG flash writer."""

from __future__ import annotations

import argparse
import json
import logging
import os
import sys
import tempfile
import time
from pathlib import Path

from . import __version__
from .d2xx import D2XXLibrary
from .errors import (
    EXIT_HARDWARE,
    EXIT_OK,
    EXIT_USAGE,
    GWriterError,
    ProgrammingError,
    ProtocolError,
    UsageError,
)
from .image import xcrc32
from .session import (
    WriterSession,
    default_flash_config_path,
    default_inc_path,
    load_prepared_image,
    normalize_jtag_swap,
)


log = logging.getLogger("gwriter")


def _int_auto(value):
    try:
        return int(str(value), 0)
    except (TypeError, ValueError):
        raise argparse.ArgumentTypeError("invalid integer: {!r}".format(value))


def _parse_range(text):
    if "-" not in text:
        raise argparse.ArgumentTypeError("range must be START-END")
    left, right = text.split("-", 1)
    return _int_auto(left), _int_auto(right)


def _jtag_swap_type(text):
    try:
        return normalize_jtag_swap(text)
    except ValueError as exc:
        raise argparse.ArgumentTypeError(str(exc))


def _positive_int(text):
    value = _int_auto(text)
    if value <= 0:
        raise argparse.ArgumentTypeError("must be > 0")
    return value


def _nonnegative_int(text):
    value = _int_auto(text)
    if value < 0:
        raise argparse.ArgumentTypeError("must be >= 0")
    return value


class _StrictParser(argparse.ArgumentParser):
    def error(self, message):
        # The plan assigns exit code 1 to CLI/parameter errors (argparse's
        # built-in default is 2, which is our hardware-error code).
        self.print_usage(sys.stderr)
        self.exit(EXIT_USAGE, "{}: error: {}\n".format(self.prog, message))


def _add_global_options(parser, suppress_defaults=False):
    def default(value):
        return argparse.SUPPRESS if suppress_defaults else value

    parser.add_argument(
        "--serial", default=default(None), help="explicit FTDI serial number"
    )
    parser.add_argument(
        "--channel",
        choices=("a", "b"),
        default=default("a"),
        help="MPSSE channel/interface (default: a)",
    )
    parser.add_argument(
        "--index",
        type=_nonnegative_int,
        default=default(None),
        help="direct D2XX device-list index (overrides --serial/--channel)",
    )
    parser.add_argument(
        "--clock",
        type=_positive_int,
        default=default(1_000_000),
        help="JTAG clock in Hz (default: 1000000; maximum 6000000)",
    )
    parser.add_argument(
        "--slow", action="store_true", default=default(False),
        help="use the original slow 100 kHz clock",
    )
    parser.add_argument(
        "--config", dest="inc", default=default(None),
        help="inc file (default: writer/inc)",
    )
    parser.add_argument(
        "--flash-config", dest="flash_config", default=default(None),
        help="flash_config.json (default: writer/artifacts/flash_config.json)",
    )
    parser.add_argument(
        "--force-jtag", action="store_true", default=default(False),
        help="ignore inc's USB-CDC selection and use JTAG",
    )
    parser.add_argument(
        "--jtag-swap",
        dest="jtag_swap",
        type=_jtag_swap_type,
        default=default("auto"),
        metavar="{auto,off,on}",
        help=(
            "JTAG pin mapping: auto-detect MDIX-style (default), off/normal "
            "(TCK=AD0, TMSC=AD1), or on/swapped (TCK=AD1, TMSC=AD0)"
        ),
    )
    parser.add_argument(
        "--d2xx-lib", dest="d2xx_lib", default=default(None),
        help="path to libftd2xx.so (default: GWITER_D2XX_LIBRARY or libftd2xx.so)",
    )
    parser.add_argument("--verbose", "-v", action="store_true", default=default(False))
    parser.add_argument("--log-file", dest="log_file", default=default(None))
    parser.add_argument("--json", action="store_true", default=default(False))
    parser.add_argument("--yes", "-y", action="store_true", default=default(False))
    parser.add_argument("--dry-run", action="store_true", default=default(False))
    parser.add_argument(
        "--repeat", type=_positive_int, default=default(1),
        help="run the command N times, stopping at the first failure",
    )
    parser.add_argument(
        "--retry", type=_nonnegative_int, default=default(0),
        help="retry a failed attempt N times (fresh session each time)",
    )
    parser.add_argument(
        "--list", dest="list_devices", action="store_true", default=default(False),
        help="list discovered FTDI interfaces and exit",
    )


def build_parser():
    parser = _StrictParser(
        prog="gwriter",
        description=(
            "FTDI MPSSE two-wire JTAG writer for GSV2201S-class SPI NOR boards. "
            "The destructive commands require --yes (or a terminal confirmation)."
        ),
    )
    parser.add_argument("--version", action="version", version="gwriter " + __version__)
    _add_global_options(parser, suppress_defaults=False)
    subs = parser.add_subparsers(dest="command", metavar="COMMAND")

    def add_command(name, help_text, aliases=None):
        sp = subs.add_parser(name, help=help_text, aliases=aliases or [])
        _add_global_options(sp, suppress_defaults=True)
        return sp

    sp = add_command("list-devices", "list FTDI D2XX interfaces", ["list"])
    sp.set_defaults(handler="list")

    sp = add_command("probe", "reset JTAG and probe DTM/DM/misa/SPI/Flash ID")
    sp.set_defaults(handler="probe")

    sp = add_command("info", "show the same detailed link/flash information as probe")
    sp.set_defaults(handler="probe")

    sp = add_command("erase", "erase 64 KiB blocks or the whole chip")
    group = sp.add_mutually_exclusive_group()
    group.add_argument("--chip", action="store_true", help="issue chip erase")
    group.add_argument(
        "--range",
        dest="erase_range",
        type=_parse_range,
        metavar="START-END",
        help="byte range [START,END), erased in containing 64 KiB blocks",
    )
    sp.add_argument("--resume", action="store_true", help="resume the hart after erase")
    sp.set_defaults(handler="erase")

    sp = add_command("program", "program a firmware image into SPI NOR")
    sp.add_argument("--file", "-f", dest="file", required=True)
    sp.add_argument(
        "--offset", type=_int_auto, default=0,
        help="target flash byte offset (default: 0)",
    )
    sp.add_argument(
        "--no-header-shift", action="store_true",
        help="disable the original 4096-byte SVID-header shift",
    )
    sp.add_argument("--erase", action="store_true", help="erase the target range first")
    sp.add_argument(
        "--chip-erase", action="store_true",
        help="with --erase, use chip erase instead of 64 KiB block erase",
    )
    sp.add_argument("--verify", action="store_true", help="verify CRC after programming")
    sp.add_argument("--resume", action="store_true", help="resume the hart afterwards")
    sp.set_defaults(handler="program")

    sp = add_command("verify", "verify a firmware image against flash")
    sp.add_argument("--file", "-f", dest="file", required=True)
    sp.add_argument("--offset", type=_int_auto, default=0)
    sp.add_argument("--no-header-shift", action="store_true")
    sp.add_argument(
        "--readback", action="store_true",
        help="read all bytes and compare exactly instead of using flash CRC",
    )
    sp.set_defaults(handler="verify")

    sp = add_command("read", "read SPI NOR through the XIP window into a local file")
    sp.add_argument("--offset", type=_int_auto, default=0)
    sp.add_argument("--length", type=_int_auto, required=True)
    sp.add_argument("--out", "-o", dest="out", required=True)
    sp.add_argument("--resume", action="store_true")
    sp.set_defaults(handler="read")

    sp = add_command(
        "write",
        "full production flow: erase -> program -> verify -> protect -> resume",
        ["auto"],
    )
    sp.add_argument("--file", "-f", dest="file", required=True)
    sp.add_argument("--offset", type=_int_auto, default=0)
    sp.add_argument("--no-header-shift", action="store_true")
    sp.add_argument(
        "--chip-erase", action="store_true",
        help="use chip erase instead of erasing only the target blocks",
    )
    sp.add_argument("--no-verify", action="store_true")
    sp.add_argument("--no-resume", action="store_true")
    sp.add_argument("--no-sr-protect", action="store_true")
    sp.set_defaults(handler="write")
    return parser


def configure_logging(verbose=False, log_file=None):
    logger = logging.getLogger("gwriter")
    logger.setLevel(logging.DEBUG if verbose else logging.INFO)
    logger.handlers[:] = []
    logger.propagate = False
    fmt = "%(asctime)s %(levelname)s %(name)s: %(message)s"
    formatter = logging.Formatter(fmt if verbose else "%(levelname)s: %(message)s")
    stderr = logging.StreamHandler(sys.stderr)
    stderr.setFormatter(formatter)
    logger.addHandler(stderr)
    if log_file:
        try:
            parent = Path(log_file).expanduser().resolve().parent
            if not parent.exists():
                raise OSError("parent directory does not exist: {}".format(parent))
            fh = logging.FileHandler(str(Path(log_file).expanduser()), encoding="utf-8")
        except OSError as exc:
            raise UsageError("cannot open log file {}: {}".format(log_file, exc))
        fh.setFormatter(logging.Formatter(fmt))
        logger.addHandler(fh)


def _as_int(value):
    return _int_auto(value)


def _effective_clock(args):
    if getattr(args, "slow", False):
        return 100_000
    return int(args.clock)


def _make_session(args):
    return WriterSession(
        serial=args.serial,
        channel=args.channel,
        index=args.index,
        clock_hz=_effective_clock(args),
        inc_path=args.inc or default_inc_path(),
        flash_config_path=args.flash_config or default_flash_config_path(),
        force_jtag=args.force_jtag,
        d2xx_library=args.d2xx_lib,
        jtag_swap=getattr(args, "jtag_swap", "auto"),
    )


def _program_call(stage, function, *args, **kwargs):
    try:
        return function(*args, **kwargs)
    except ProtocolError as exc:
        raise ProgrammingError("{} failed: {}".format(stage, exc)) from exc


def _preflight_destructive(args, handler):
    """Refuse destructive non-interactive use before touching hardware."""

    if handler not in ("erase", "program", "write"):
        return
    if args.dry_run or args.yes:
        return
    if not sys.stdin.isatty():
        raise UsageError(
            "refusing destructive operation without --yes; "
            "pass --yes for unattended use, or --dry-run to preview."
        )


def _confirm(args, description):
    if args.dry_run:
        return
    if args.yes:
        return
    if not sys.stdin.isatty():
        raise UsageError(
            "refusing destructive operation without --yes: {}. "
            "Pass --yes for unattended use, or --dry-run to preview.".format(
                description
            )
        )
    sys.stdout.write(description + "\nProceed? [y/N] ")
    sys.stdout.flush()
    answer = sys.stdin.readline().strip().lower()
    if answer not in ("y", "yes"):
        raise UsageError("aborted by user")


def _image_info(prepared, path):
    return {
        "file": str(path),
        "file_bytes": prepared.original_size,
        "program_bytes": prepared.program_size,
        "offset": prepared.offset,
        "program_shift": prepared.program_shift,
        "truncated": prepared.truncated,
        "crc32": "0x{:08x}".format(prepared.crc32),
    }


def _load_image(args, capacity):
    prep = load_prepared_image(
        args.file,
        capacity,
        offset=args.offset,
        allow_header_shift=(args.offset == 0 and not args.no_header_shift),
    )
    if prep.truncated:
        log.warning(
            "input file is larger than the available flash range; only the first "
            "%d bytes are used (matching the original tool's truncation)",
            prep.program_size,
        )
    if prep.program_shift:
        log.info(
            "detected SVID header %s; prepended 4096-byte shift",
            prep.tag_payload.hex().upper(),
        )
    return prep


def _emit_result(result, as_json=False):
    if as_json:
        sys.stdout.write(json.dumps(result, ensure_ascii=False, sort_keys=True) + "\n")
        return
    for key, value in result.items():
        if isinstance(value, bool):
            text = "true" if value else "false"
        elif value is None:
            text = ""
        elif isinstance(value, (list, tuple)):
            text = ",".join(str(x) for x in value)
        else:
            text = str(value)
        sys.stdout.write("{}={}\n".format(key, text))


def _do_list(args):
    library = D2XXLibrary(args.d2xx_lib)
    devices = library.list_devices()
    try:
        version = library.library_version()
    except GWriterError:
        version = None
    if args.json:
        _emit_result(
            {
                "d2xx_version": (
                    "0x{:08x}".format(version) if version is not None else None
                ),
                "devices": [d.as_dict() for d in devices],
            },
            True,
        )
    else:
        if version is not None:
            print("# D2XX library version 0x{:08x}".format(version))
        if not devices:
            print("# No FTDI D2XX devices found")
        else:
            print("# idx  open  type       serial            description")
            for d in devices:
                print(
                    "{:<5} {:<5} {:<10} {:<17} {}".format(
                        d.index,
                        "yes" if d.is_open else "no",
                        d.type_name,
                        d.serial or "<unavailable>",
                        d.description or "<unavailable>",
                    )
                )
                if d.is_open and not d.serial:
                    print(
                        "#   interface is open (or held by ftdi_sio); "
                        "see docs/LINUX_USAGE.md"
                    )
    return EXIT_OK


def _execute_once(args):
    handler = getattr(args, "handler", None)
    if handler == "list" or getattr(args, "list_devices", False):
        return _do_list(args)
    _preflight_destructive(args, handler)

    with _make_session(args) as session:
        if handler == "probe":
            result = session.probe_result()
            if args.verbose:
                for line in session.dm_lines:
                    log.info("DM: %s", line)
            _emit_result(result, args.json)
            return EXIT_OK

        if handler == "erase":
            range_start = range_end = None
            if args.erase_range:
                range_start, range_end = args.erase_range
                if range_start < 0 or range_end <= range_start or range_end > session.capacity:
                    raise UsageError(
                        "erase range 0x{:x}-0x{:x} is outside flash capacity 0x{:x}".format(
                            range_start, range_end, session.capacity
                        )
                    )
            planned = (
                "chip erase"
                if args.chip
                else "erase 64 KiB blocks for range 0x{:x}-0x{:x}".format(
                    range_start if range_start is not None else 0,
                    range_end if range_end is not None else session.capacity,
                )
            )
            if args.dry_run:
                _emit_result(
                    {
                        "result": "DRY-RUN",
                        "dry_run": True,
                        "action": planned,
                        "flash_id": "0x{:08x}".format(session.flash_id),
                    },
                    args.json,
                )
                return EXIT_OK
            _confirm(args, "{} on flash {}".format(planned, "0x{:08x}".format(session.flash_id)))
            result = _program_call(
                "erase",
                session.erase,
                chip=args.chip, range_start=range_start, range_end=range_end
            )
            if args.resume:
                session.resume()
                result["resumed"] = True
            _emit_result(result, args.json)
            return EXIT_OK

        if handler in ("program", "verify", "write"):
            session.require_supported_flash()
            prepared = _load_image(args, session.capacity)
            image_info = _image_info(prepared, args.file)
            if handler == "verify":
                if args.dry_run:
                    plan = {
                        "result": "DRY-RUN",
                        "dry_run": True,
                        "action": "verify",
                        "readback": bool(args.readback),
                        "flash_id": "0x{:08x}".format(session.flash_id),
                    }
                    plan.update(image_info)
                    _emit_result(plan, args.json)
                    return EXIT_OK
                result = session.verify_image(prepared, readback=args.readback)
                result.update(image_info)
                _emit_result(result, args.json)
                return EXIT_OK
            if handler == "program":
                if args.chip_erase and not args.erase:
                    raise UsageError("--chip-erase requires --erase")
                plan = {
                    "result": "DRY-RUN",
                    "dry_run": True,
                    "action": "program",
                    "verify": bool(args.verify),
                    "erase": bool(args.erase),
                    "chip_erase": bool(args.chip_erase),
                    "resume": bool(args.resume),
                    "flash_id": "0x{:08x}".format(session.flash_id),
                }
                plan.update(image_info)
                if args.dry_run:
                    _emit_result(plan, args.json)
                    return EXIT_OK
                _confirm(
                    args,
                    "program {} at flash offset 0x{:x} ({} bytes), erase={}, verify={}".format(
                        args.file,
                        prepared.offset,
                        prepared.program_size,
                        bool(args.erase),
                        bool(args.verify),
                    ),
                )
                if args.erase:
                    erase_result = _program_call(
                        "erase",
                        session.erase,
                        chip=args.chip_erase,
                        range_start=prepared.offset,
                        range_end=prepared.offset + prepared.program_size,
                    )
                    log.info("pre-program erase complete: %s", erase_result["mode"])
                _program_call("program", session.program_image, prepared)
                result = {
                    "result": "PASS",
                    "bytes": prepared.program_size,
                    "offset": prepared.offset,
                    "flash_id": "0x{:08x}".format(session.flash_id),
                    "crc32": image_info["crc32"],
                    "programmed": True,
                }
                if args.verify:
                    verify_result = session.verify_image(prepared, readback=False)
                    result["verified"] = True
                    result["verify_blocks"] = verify_result.get("blocks", 0)
                if args.resume:
                    session.resume()
                    result["resumed"] = True
                _emit_result(result, args.json)
                return EXIT_OK
            # handler == write / auto
            plan = {
                "result": "DRY-RUN",
                "dry_run": True,
                "action": "write",
                "chip_erase": bool(args.chip_erase),
                "verify": not bool(args.no_verify),
                "resume": not bool(args.no_resume),
                "sr_protect": (
                    bool(session.inc.sr_protect) and not bool(args.no_sr_protect)
                ),
                "flash_id": "0x{:08x}".format(session.flash_id),
            }
            plan.update(image_info)
            if args.dry_run:
                _emit_result(plan, args.json)
                return EXIT_OK
            _confirm(
                args,
                "full write of {} at 0x{:x} ({} bytes, {}), then {}".format(
                    args.file,
                    prepared.offset,
                    prepared.program_size,
                    "chip erase" if args.chip_erase else "block erase",
                    "verify CRC and resume" if not args.no_verify else "resume",
                ),
            )
            result = _program_call(
                "write",
                session.auto_write,
                prepared,
                chip_erase=args.chip_erase,
                verify=not args.no_verify,
                sr_protect=(None if not args.no_sr_protect else False),
                resume=not args.no_resume,
            )
            result.update(image_info)
            result["flash_name"] = session.flash_selection.config.flash_name
            _emit_result(result, args.json)
            return EXIT_OK

        if handler == "read":
            offset = int(args.offset)
            length = int(args.length)
            if offset < 0 or length < 0 or offset + length > session.capacity:
                raise UsageError(
                    "read range 0x{:x}+0x{:x} exceeds flash capacity 0x{:x}".format(
                        offset, length, session.capacity
                    )
                )
            out_path = Path(args.out).expanduser()
            if args.dry_run:
                _emit_result(
                    {
                        "result": "DRY-RUN",
                        "dry_run": True,
                        "action": "read",
                        "offset": offset,
                        "length": length,
                        "out": str(out_path),
                    },
                    args.json,
                )
                return EXIT_OK
            if not out_path.parent.exists():
                raise UsageError(
                    "output directory does not exist: {}".format(out_path.parent)
                )
            data = session.flash.read(offset, length)
            fd, tmp_name = tempfile.mkstemp(
                prefix=".gwriter-", suffix=".tmp", dir=str(out_path.parent)
            )
            try:
                with os.fdopen(fd, "wb") as handle:
                    handle.write(data)
                os.replace(tmp_name, str(out_path))
            except Exception:
                try:
                    os.unlink(tmp_name)
                except OSError:
                    pass
                raise
            if args.resume:
                session.resume()
            _emit_result(
                {
                    "result": "PASS",
                    "offset": offset,
                    "length": length,
                    "out": str(out_path),
                    "crc32": "0x{:08x}".format(xcrc32(data)),
                    "resumed": bool(args.resume),
                },
                args.json,
            )
            return EXIT_OK

    raise UsageError("unsupported command: {}".format(handler))


def _run_with_retries(args):
    total_attempts = int(args.repeat)
    for iteration in range(1, total_attempts + 1):
        if total_attempts > 1:
            log.info("iteration %d/%d", iteration, total_attempts)
        for attempt in range(1, int(args.retry) + 2):
            try:
                rc = _execute_once(args)
                if rc != 0:
                    return rc
                # Only leave the retry loop; --repeat must start the next
                # complete iteration.
                break
            except GWriterError as exc:
                log.error("%s", exc)
                if attempt <= int(args.retry):
                    log.warning(
                        "attempt %d failed; retrying (%d/%d)",
                        attempt,
                        attempt,
                        int(args.retry),
                    )
                    time.sleep(0.2)
                    continue
                return int(exc.exit_code)
            except KeyboardInterrupt:
                log.error("interrupted")
                return 130
            except BrokenPipeError:
                return EXIT_OK
            except Exception as exc:  # unexpected library/runtime failure
                if getattr(args, "verbose", False):
                    log.exception("unexpected error: %s", exc)
                else:
                    log.error("unexpected error: %s", exc)
                if attempt <= int(args.retry):
                    log.warning("attempt %d failed; retrying", attempt)
                    time.sleep(0.2)
                    continue
                return EXIT_HARDWARE
    return EXIT_OK


def main(argv=None):
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        configure_logging(getattr(args, "verbose", False), getattr(args, "log_file", None))
    except UsageError as exc:
        sys.stderr.write("ERROR: {}\n".format(exc))
        return EXIT_USAGE
    if args.list_devices:
        return _run_with_retries(args)
    if not args.command:
        parser.print_help(sys.stderr)
        return EXIT_USAGE
    return _run_with_retries(args)
