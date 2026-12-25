"""Configuration files used by the original G-Writer tool."""

from __future__ import annotations

import json
from dataclasses import dataclass, fields
from pathlib import Path

from .errors import UsageError


# The six 512 KiB / 256-byte-page parts hardcoded in the original riscv.cs.
# The shipped flash_config.json has a wrong flash_id for gd25q40, so these
# overrides are authoritative for these parts.
KNOWN_512K_FLASH_IDS = (
    1261768,  # 0x1340C8 GD25Q40
    1269893,  # 0x136085
    1258078,  # 0x13325E
    1269854,  # 0x13605E
    1261600,  # 0x134020
    1269939,  # 0x1360B3
)


@dataclass
class IncConfig:
    sr_protect: bool = False
    fe2p: bool = True
    dual_partition: bool = False
    partition_size: int = 0
    boot_from_p1: bool = False
    usb_path: bool = False
    force_default_flash: bool = False


def load_inc(path):
    """Parse the original seven-field ``inc`` file.

    The original uses U+FF0C FULLWIDTH COMMA as the field separator.  A normal
    ASCII comma is accepted as a convenience, but files with the original
    separator are parsed identically to the Windows program.
    """

    path = Path(path)
    if not path.exists():
        raise UsageError("inc configuration file not found: {}".format(path))
    try:
        line = path.read_text(encoding="utf-8-sig").splitlines()
    except OSError as exc:
        raise UsageError("cannot read inc configuration {}: {}".format(path, exc))
    first = line[0] if line else ""
    if "，" in first:
        parts = first.split("，")
    else:
        parts = first.split(",")
    parts = [p.strip() for p in parts]
    # The Windows save_config() writes a trailing separator, so an empty extra
    # field is valid.  The first seven fields are significant.
    if len(parts) < 7:
        raise UsageError(
            "inc configuration {} must contain seven fields separated by '，'".format(
                path
            )
        )
    try:
        vals = [int(parts[i]) for i in range(7)]
    except ValueError as exc:
        raise UsageError("inc configuration {} has a non-numeric field".format(path))
    if vals[3] not in (0, 1, 2):
        raise UsageError(
            "inc configuration {}: partition_size must be 0, 1, or 2".format(path)
        )
    return IncConfig(
        sr_protect=vals[0] == 1,
        fe2p=vals[1] == 1,
        dual_partition=vals[2] == 1,
        partition_size=vals[3],
        boot_from_p1=vals[4] == 1,
        usb_path=vals[5] == 1,
        force_default_flash=vals[6] == 1,
    )


@dataclass
class FlashConfig:
    flash_name: str = "default Flash"
    flash_id: int = 0
    flash_sr_bytes: int = 1
    flash_page_size: int = 256
    flash_size: int = 524288
    flash_boot_offset: int = 0
    flash_boot_length: int = 0
    flash_partition_1_offset: int = 0
    flash_partition_1_length: int = 0
    flash_partition_2_offset: int = 0
    flash_partition_2_length: int = 0
    cmd_rd_sr: int = 5
    cmd_wr_en: int = 6
    cmd_wr_dis: int = 4
    cmd_wr_sr_en: int = 80
    cmd_wr_sr: int = 1
    cmd_chip_erase: int = 199
    cmd_sector_erase: int = 32
    cmd_page_program: int = 2

    @classmethod
    def from_mapping(cls, raw):
        int_fields = {
            f.name
            for f in fields(cls)
            if f.name != "flash_name"
        }
        clean = {}
        for key, value in dict(raw).items():
            if key == "flash_name":
                clean[key] = str(value)
            elif key in int_fields:
                try:
                    clean[key] = int(value)
                except (TypeError, ValueError):
                    raise UsageError(
                        "flash_config.json field {!r} is not an integer: {!r}".format(
                            key, value
                        )
                    )
        return cls(**clean)

    def validate(self):
        if self.flash_page_size <= 0 or self.flash_page_size > self.flash_size:
            raise UsageError(
                "invalid flash_page_size {} for flash {}".format(
                    self.flash_page_size, self.flash_name
                )
            )
        return self


def load_flash_configs(path):
    path = Path(path)
    if not path.exists():
        raise UsageError("flash_config.json not found: {}".format(path))
    try:
        raw = json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError) as exc:
        raise UsageError("cannot parse flash config {}: {}".format(path, exc))
    if not isinstance(raw, list):
        raise UsageError("{} must contain a JSON array".format(path))
    return [FlashConfig.from_mapping(item).validate() for item in raw]


def default_flash_config(flash_id=0):
    return FlashConfig(
        flash_name="default Flash",
        flash_id=int(flash_id),
        flash_sr_bytes=1,
        flash_page_size=256,
        flash_size=524288,
        cmd_rd_sr=5,
        cmd_wr_en=6,
        cmd_wr_dis=4,
        cmd_wr_sr_en=80,
        cmd_wr_sr=1,
        cmd_chip_erase=199,
        cmd_sector_erase=32,
        cmd_page_program=2,
    )


@dataclass
class FlashSelection:
    config: FlashConfig
    flash_id: int
    known_id: bool
    matched_config: bool
    capacity: int


def select_flash_config(flash_id, configs, force_default=False):
    """Return the effective flash description or None for an unknown part.

    The original flow:
      1. searches flash_config.json by flash_id;
      2. if not found, accepts the six hardcoded IDs or force_default;
      3. always forces 512 KiB for those six IDs.
    """

    flash_id = int(flash_id)
    found = None
    for cfg in configs:
        if int(cfg.flash_id) == flash_id:
            found = cfg
            break
    known = flash_id in KNOWN_512K_FLASH_IDS
    if found is not None:
        cfg = FlashConfig.from_mapping(found.__dict__)
    elif known or force_default:
        cfg = default_flash_config(flash_id)
    else:
        return None
    capacity = 524288 if known else int(cfg.flash_size)
    if capacity <= 0:
        raise UsageError("flash {} has invalid capacity {}".format(cfg.flash_name, capacity))
    return FlashSelection(
        config=cfg,
        flash_id=flash_id,
        known_id=known,
        matched_config=found is not None,
        capacity=capacity,
    )
