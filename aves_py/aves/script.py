"""AVES chapter and paragraph parser."""
import re
import shlex
import time
from pathlib import Path

from .device import Bus


def parse(path: Path, section: str | None = None, preview: bool = False) -> list:
    """Validate and expand the selected paragraphs before touching the bus."""
    _, expand = load(path)
    return expand(section, preview)


def load(path: Path):
    """Read the script once and return its paragraph paths and expansion function."""
    blocks = {}
    order = []
    chapter = page = ""
    current = None
    for number, raw in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        line = re.split("[;；]", raw, maxsplit=1)[0].strip()
        if not line:
            continue
        if line.startswith("#"):
            chapter = line.strip("# ")
            page = ""
            current = None
        elif line.startswith("%"):
            page = line.strip("% ")
            current = None
        elif line.startswith(":"):
            key = (chapter, page, line.strip(": "))
            current = []
            blocks.setdefault(key, []).append(current)
            order.append((key, current))
        elif line.lower() == "end":
            current = None
        elif current is not None:
            # GSV6221 termination calibration has unmarked annotations.
            line = re.split(r"\s+(?=term_cal_swing=|\[7\]\s+term_code\b)", line, maxsplit=1)[0]
            args = shlex.split(line)
            if args[0].lower() == "include" and args[1:2] == ["this"] and len(args) in (4, 5):
                current.append(tuple(args[2:]))
            elif args[0].lower() == "delay" and len(args) == 2 and args[1].isdigit():
                current.append(int(args[1]))
            elif len(args) in (2, 3) and all(re.fullmatch("[0-9a-fA-F]+", a) for a in args):
                address = int(args[0], 16)
                if address > 254 or address % 2 or len(args[-1]) > 2 or len(args[1]) > 4:
                    current.append(f"INVALID {path}:{number}: {line}")
                    continue
                prefix = int(args[1], 16).to_bytes((len(args[1]) + 1) // 2, "big") if len(args) == 3 else b""
                current.append((address >> 1, prefix + bytes([int(args[-1], 16)])))
            else:
                raise ValueError(f"{path}:{number}: {line}")

    def expand(key, active, preview, selected=None):
        if key in active:
            raise ValueError(f"recursive include: {key}")
        for block in blocks[key] if selected is None else [selected]:
            for op in block:
                if isinstance(op, str) and not preview:
                    raise ValueError(op)
                if isinstance(op, tuple) and isinstance(op[0], str):
                    matches = [k for k in blocks if tuple(x for x in k if x) == op]
                    if len(matches) != 1 or len(blocks[matches[0]]) != 1:
                        if preview:
                            yield f"UNRESOLVED INCLUDE {op}"
                            continue
                        raise ValueError(f"unresolved include: {op}")
                    yield from expand(matches[0], active | {key}, preview)
                else:
                    yield op

    def operations(section=None, preview=False):
        keys = {k for k in blocks if section is None or k[-1] == section or k == section}
        if not keys or section and (len(keys) != 1 or len(blocks[next(iter(keys))]) != 1):
            raise ValueError(f"missing or ambiguous section: {section}")
        return [op for key, block in order if key in keys
                for op in expand(key, set(), preview, block)]

    return list(blocks), operations


def run(ops: list, bus: Bus | None) -> None:
    """Print the sequence and execute it when a bus is supplied."""
    for op in ops:
        if isinstance(op, str):
            print(op)
        elif isinstance(op, int):
            print(f"delay {op} ms")
            if bus is not None:
                time.sleep(op / 1000)
        else:
            address, data = op
            print(f"{address << 1:02X} {data.hex(' ').upper()}")
            if bus is not None:
                bus.exchange(address, data)
