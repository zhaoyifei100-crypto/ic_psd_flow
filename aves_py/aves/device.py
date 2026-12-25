"""AVES XML and byte-oriented I2C access."""
from dataclasses import dataclass
from pathlib import Path
from typing import Protocol
from xml.etree import ElementTree as ET


class Bus(Protocol):
    """Exchange bytes using seven-bit I2C addresses."""

    def exchange(self, address: int, data: bytes, count: int = 0) -> bytes:
        """Write data and optionally read count bytes after a repeated start."""
        ...


class Mock:
    """In-memory register store with a transaction trace."""

    def __init__(self, width: int = 2):
        """Initialize an empty register bank with the specified address width in bytes."""
        self.width = width
        self.memory = {}
        self.trace = []

    def exchange(self, address: int, data: bytes, count: int = 0) -> bytes:
        """Record a transaction and return the requested register bytes."""
        self.trace.append((address, data, count))
        reg = int.from_bytes(data[:self.width], "big")
        for offset, value in enumerate(data[self.width:]):
            self.memory[address, reg + offset] = value
        return bytes(self.memory.get((address, reg + i), 0) for i in range(count))


@dataclass
class Field:
    """A logical value assembled from one or more register bytes."""

    name: str
    interface: str
    address: str
    slave: int
    width: int
    size: int
    default: str
    labels: dict[int, str]
    masks: dict[int, int]
    shifts: dict[int, int]

    def read(self, bus: Bus) -> int:
        """Read and combine the masked register bytes."""
        value = 0
        for reg, mask in self.masks.items():
            raw = bus.exchange(self.slave, reg.to_bytes(self.width, "big"), 1)[0]
            shift = self.shifts[reg]
            value |= (raw & mask) >> shift if shift >= 0 else (raw & mask) << -shift
        return value

    def write(self, bus: Bus, value: int) -> None:
        """Validate the value and preserve unrelated bits in each register."""
        if not 0 <= value < 1 << self.size:
            raise ValueError(f"{self.name}: expected unsigned {self.size}-bit value")
        pending = []
        for reg, mask in self.masks.items():
            prefix = reg.to_bytes(self.width, "big")
            shift = self.shifts[reg]
            bits = value << shift if shift >= 0 else value >> -shift
            previous = bus.exchange(self.slave, prefix, 1)[0] if mask != 255 else 0
            pending.append(prefix + bytes([(previous & ~mask) | (bits & mask)]))
        for data in pending:
            bus.exchange(self.slave, data)


def _mapping(text: str) -> dict[int, int]:
    return {int(k, 0): int(v, 0) for k, v in
            (part.split(":") for part in text.strip("{}").split(","))}


class Device:
    """Register map indexed by interface and field name."""

    def __init__(self, path: Path):
        """Load an AVES device XML with byte-wide registers."""
        root = ET.parse(path).find("device")
        if root is None:
            raise ValueError("missing device")
        self.name = root.findtext("name")
        self.caption = root.findtext("caption")
        self.interfaces = {}
        self.fields = []
        for node in root.findall("interface"):
            name = node.findtext("name")
            slave = int(node.findtext("address"), 0)
            width = int(node.findtext("raddr_wordsize"))
            if slave % 2 or slave > 254 or width not in (8, 16) or node.findtext("wordsize") != "8":
                raise ValueError(f"unsupported interface {name}")
            self.interfaces[name] = (slave >> 1, width // 8)
            for item in node.findall("field"):
                masks = _mapping(item.findtext("mask"))
                shifts = _mapping(item.findtext("shift"))
                if masks.keys() != shifts.keys() or any(not 0 < m <= 255 for m in masks.values()):
                    raise ValueError(f"invalid mask/shift for {item.findtext('name')}")
                labels = {int(x.get("index"), 0): x.text for x in item.findall("indexval")}
                self.fields.append(Field(item.findtext("name"), name, item.findtext("address"),
                                         slave >> 1, width // 8, int(item.findtext("size")),
                                         item.findtext("defaultvalue"), labels, masks, shifts))

    def resolve(self, name: str, interface: str | None = None) -> Field:
        """Resolve exactly one field, requiring an interface for ambiguous names."""
        matches = [f for f in self.fields if f.name == name and
                   (interface is None or f.interface == interface)]
        if len(matches) != 1:
            raise ValueError(f"{name}: {len(matches)} matches, check --interface")
        return matches[0]
