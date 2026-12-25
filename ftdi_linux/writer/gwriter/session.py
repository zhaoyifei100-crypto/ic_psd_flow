"""High-level session: connect -> examine -> flash operations."""

from __future__ import annotations

import logging
import time
from pathlib import Path

from .config import (
    default_flash_config,
    load_flash_configs,
    load_inc,
    select_flash_config,
)
from .d2xx import D2XXLibrary
from .device import select_device, validate_open_candidate
from .errors import GWriterError, ProtocolError, UsageError, VerificationError
from .flash import FlashController
from .image import iter_page_chunks, prepare_image, xcrc32
from .jtag import JtagEngine
from .riscv import RiscvDebug


log = logging.getLogger(__name__)


def project_root():
    return Path(__file__).resolve().parent.parent


def default_inc_path():
    return project_root() / "inc"


def default_flash_config_path():
    return project_root() / "artifacts" / "flash_config.json"


def default_artifacts_dir():
    return project_root() / "artifacts"


def _hex32(value):
    return "0x{:08x}".format(int(value) & 0xFFFFFFFF)


_JTAG_SWAP_ALIASES = {
    "auto": "auto",
    "off": "off",
    "normal": "off",
    "no": "off",
    "on": "on",
    "swap": "on",
    "swapped": "on",
    "yes": "on",
}


def normalize_jtag_swap(value):
    key = str(value).strip().lower()
    if key not in _JTAG_SWAP_ALIASES:
        raise ValueError(
            "jtag swap must be auto, off/normal, or on/swapped: {!r}".format(value)
        )
    return _JTAG_SWAP_ALIASES[key]


def looks_like_riscv_dtm(idcode, dtmcs):
    """Cheap auto-MDIX-style sanity check before a full probe."""

    if idcode in (0, 0xFFFFFFFF):
        return False
    if (idcode & 1) != 1:  # IEEE 1149.1 IDCODE always has version bit 0 = 1
        return False
    version = dtmcs & 0xF
    abits = (dtmcs >> 4) & 0x3F
    return version == 1 and 1 <= abits <= 16


def load_prepared_image(path, capacity, offset=0, allow_header_shift=True):
    path = Path(path)
    try:
        raw = path.read_bytes()
    except OSError as exc:
        raise UsageError("cannot read firmware file {}: {}".format(path, exc))
    return prepare_image(
        raw,
        capacity,
        offset=offset,
        allow_header_shift=allow_header_shift,
    )


class WriterSession:
    def __init__(
        self,
        serial=None,
        channel="a",
        index=None,
        clock_hz=1_000_000,
        inc_path=None,
        flash_config_path=None,
        force_jtag=False,
        d2xx_library=None,
        jtag_swap="auto",
    ):
        self.serial = serial
        self.channel = channel
        self.index = index
        self.clock_hz = int(clock_hz)
        self.inc_path = Path(inc_path) if inc_path else default_inc_path()
        self.flash_config_path = (
            Path(flash_config_path)
            if flash_config_path
            else default_flash_config_path()
        )
        self.force_jtag = bool(force_jtag)
        self.d2xx_library = d2xx_library
        try:
            self.jtag_swap = normalize_jtag_swap(jtag_swap)
        except ValueError as exc:
            raise UsageError(str(exc))
        self.swap_active = False
        self.d2xx = None
        self.handle = None
        self.jtag = None
        self.debug = None
        self.flash = None
        self.device_info = None
        self.inc = None
        self.flash_selection = None
        self.capacity = 0
        self.idcode = 0
        self.spi_version = 0
        self.flash_id = 0
        self.flash_sr = 0
        self.dm_lines = []
        self._closed = False

    def open(self):
        self._closed = False
        try:
            return self._open_unchecked()
        except BaseException:
            # __enter__ is not invoked if open() itself raises, so the handle
            # must be closed here or a retry would see an interface left open.
            self.close()
            raise

    def _open_unchecked(self):
        self.inc = load_inc(self.inc_path)
        if self.inc.usb_path and not self.force_jtag:
            raise UsageError(
                "inc field 5 selects the USB-CDC path, but this is the FTDI "
                "JTAG writer CLI. Set field 5 to 0 in the inc file, or pass "
                "--force-jtag to ignore the CDC selection."
            )
        configs = load_flash_configs(self.flash_config_path)
        self.d2xx = D2XXLibrary(self.d2xx_library)
        devices = self.d2xx.list_devices()
        selected = select_device(
            devices,
            serial=self.serial,
            channel=self.channel,
            index=self.index,
        )
        selected = validate_open_candidate(selected)
        self.device_info = selected
        self.handle = self.d2xx.open_index(selected.index)
        initial_swap = self.jtag_swap == "on"
        self.jtag = JtagEngine(
            self.handle, selected, self.clock_hz, swap=initial_swap
        )
        log.info(
            "opened FTDI index %d %s serial=%s channel=%s clock=%dHz",
            selected.index,
            selected.type_name,
            selected.serial or "<unknown>",
            self.channel.upper(),
            self.clock_hz,
        )
        self._detect_and_probe_target(configs)
        log.info(
            "JTAG pin mapping: %s",
            "swapped (TCK=AD1, TMSC=AD0)" if self.swap_active
            else "normal (TCK=AD0, TMSC=AD1)",
        )
        return self

    def _detect_and_probe_target(self, configs):
        if self.jtag_swap == "auto":
            candidates = [False, True]
        elif self.jtag_swap == "on":
            candidates = [True]
        else:
            candidates = [False]
        errors = []
        for swap in candidates:
            self.jtag.set_swap(swap)
            try:
                # Re-enter MPSSE with the selected pin mapping so InitGPIO's
                # idle bit pattern mirrors correctly after an auto fallback.
                self.jtag.initialize()
                self._probe_target(configs, swap)
                self.swap_active = swap
                break
            except GWriterError as exc:
                errors.append(
                    "{}: {}".format("swapped" if swap else "normal", exc)
                )
                if len(candidates) > 1:
                    log.warning(
                        "JTAG pin mapping %s failed during auto-detect: %s",
                        "swapped" if swap else "normal",
                        exc,
                    )
        else:
            if self.jtag_swap == "auto":
                message = "JTAG auto swap detection failed: " + "; ".join(errors)
            else:
                message = "JTAG probe failed with forced {} pin mapping: {}".format(
                    "swapped" if candidates[0] else "normal", "; ".join(errors)
                )
            raise ProtocolError(message)

    def _probe_target(self, configs, swap):
        self.jtag.jtag_reset()
        self.idcode = self.jtag.read_idcode() & 0xFFFFFFFF
        log.info(
            "JTAG idcode=%s (%s mapping)",
            _hex32(self.idcode),
            "swapped" if swap else "normal",
        )
        self.debug = RiscvDebug(self.jtag)
        dtmcs = self.debug.dtmcontrol_scan(0)
        if not looks_like_riscv_dtm(self.idcode, dtmcs):
            raise ProtocolError(
                "no valid RISC-V DTM signature with {} pin mapping "
                "(idcode={}, dtmcs={})".format(
                    "swapped" if swap else "normal",
                    _hex32(self.idcode),
                    _hex32(dtmcs),
                )
            )
        self.dm_lines = self.debug.examine_dm(dtmcontrol=dtmcs)
        for line in self.dm_lines:
            log.debug("DM: %s", line)

        self.flash = FlashController(self.debug, artifacts_dir=default_artifacts_dir())
        self.spi_version = self.flash.read_reg(0x1C)
        self.flash.disable_xip()
        self.flash.write_reg(0x64, 3870855)
        self.flash_id = self.flash.read_id()
        self.flash_selection = select_flash_config(
            self.flash_id,
            configs,
            force_default=self.inc.force_default_flash,
        )
        if self.flash_selection is not None:
            cfg = self.flash_selection.config
            self.capacity = self.flash_selection.capacity
        else:
            cfg = default_flash_config(self.flash_id)
            self.capacity = int(cfg.flash_size)
            log.warning(
                "flash ID %s is not in flash_config.json; use --flash-config or "
                "inc field 7 (force default) to program a known part",
                _hex32(self.flash_id),
            )
        self.flash.set_config(cfg, self.flash_id)
        try:
            self.flash_sr = self.flash.read_sr()
        except ProtocolError:
            if self.flash_selection is not None:
                raise
            self.flash_sr = 0
            log.warning("could not read status register for unknown flash ID")
        log.info(
            "flash id=%s name=%r capacity=%d page_size=%d sr=0x%04x",
            _hex32(self.flash_id),
            cfg.flash_name,
            self.capacity,
            cfg.flash_page_size,
            self.flash_sr,
        )
        return self

    def require_supported_flash(self):
        if self.flash_selection is None:
            raise UsageError(
                "flash ID {} is not configured. Add it to {} or set field 7 of "
                "{} to 1 to force the default 512 KiB parameters.".format(
                    _hex32(self.flash_id), self.flash_config_path, self.inc_path
                )
            )

    def probe_result(self):
        cfg = self.flash_selection.config if self.flash_selection else default_flash_config(self.flash_id)
        dtmcs = int(getattr(self.debug, "dtmcontrol", 0))
        return {
            "result": "PASS",
            "serial": self.device_info.serial,
            "device_index": self.device_info.index,
            "device_type": self.device_info.type_name,
            "channel": self.channel,
            "clock_hz": self.clock_hz,
            "jtag_idcode": _hex32(self.idcode),
            "dtmcs": _hex32(dtmcs),
            "abits": (dtmcs >> 4) & 0x3F,
            "dmstatus": _hex32(getattr(self.debug, "dmstatus", 0)),
            "misa": _hex32(getattr(self.debug, "misa", 0)),
            "spi_version": _hex32(self.spi_version),
            "flash_id": _hex32(self.flash_id),
            "flash_name": cfg.flash_name,
            "flash_capacity": self.capacity,
            "flash_page_size": cfg.flash_page_size,
            "flash_sr": "0x{:04x}".format(self.flash_sr),
            "flash_supported": self.flash_selection is not None,
            "jtag_swap": "swapped" if self.swap_active else "normal",
            "dm_info": " | ".join(self.dm_lines),
        }

    def _clear_protection_if_needed(self):
        if self.flash_sr & 0xFC:
            log.info("clearing flash status-register protection (SR=0x%04x)", self.flash_sr)
            self.flash.sr_protect(False)
            self.flash_sr = int(self.flash_sr) & ~0xFC

    def erase(self, chip=False, range_start=None, range_end=None):
        self.require_supported_flash()
        capacity = int(self.capacity)
        if chip:
            self._clear_protection_if_needed()
            log.info("chip erase requested")
            self.flash.chip_erase()
            return {
                "result": "PASS",
                "mode": "chip",
                "blocks": [],
                "flash_size": capacity,
            }
        if range_start is None and range_end is None:
            start, end = 0, capacity
        else:
            if range_start is None or range_end is None:
                raise UsageError("--range needs both START and END")
            start, end = int(range_start), int(range_end)
        if start < 0 or end <= start or end > capacity:
            raise UsageError(
                "erase range 0x{:x}-0x{:x} is outside flash [0x0, 0x{:x})".format(
                    start, end, capacity
                )
            )
        first = start // 65536
        last = (end - 1) // 65536
        max_block = (capacity - 1) // 65536
        if last > max_block:
            raise UsageError("erase range exceeds the flash address space")
        self._clear_protection_if_needed()
        log.info(
            "erasing 64 KiB blocks %d..%d (0x%x..0x%x)",
            first,
            last,
            first * 65536,
            min((last + 1) * 65536, capacity),
        )
        self.flash.erase_blocks(first, last)
        return {
            "result": "PASS",
            "mode": "blocks",
            "first_block": first,
            "last_block": last,
            "blocks": list(range(first, last + 1)),
            "byte_start": first * 65536,
            "byte_end": min((last + 1) * 65536, capacity),
            "flash_size": capacity,
        }

    def program_image(self, prepared):
        self.require_supported_flash()
        if prepared.program_size <= 0:
            raise UsageError("refusing to program an empty image")
        capacity = int(self.capacity)
        if len(self.flash.program_buff) < capacity:
            self.flash.program_buff.extend(b"\xff" * (capacity - len(self.flash.program_buff)))
        self.flash.program_buff[0:capacity] = prepared.buffer[0:capacity]
        page_size = (
            256
            if self.flash_selection.known_id
            else int(self.flash_selection.config.flash_page_size)
        )
        chunks = list(
            iter_page_chunks(
                prepared.offset, prepared.program_size, page_size, max_chunk=2048
            )
        )
        init = True
        for idx, (addr, size) in enumerate(chunks):
            self.flash.program(addr, size, init)
            init = False
            if idx % 32 == 0 or idx + 1 == len(chunks):
                done = min(addr + size - prepared.offset, prepared.program_size)
                log.info(
                    "program %d/%d bytes (%.1f%%)",
                    done,
                    prepared.program_size,
                    100.0 * done / prepared.program_size,
                )
        return {"result": "PASS", "bytes": prepared.program_size}

    def verify_image(self, prepared, readback=False):
        self.require_supported_flash()
        if prepared.program_size <= 0:
            raise UsageError("refusing to verify an empty image")
        offset = int(prepared.offset)
        length = int(prepared.program_size)
        expected = bytes(prepared.buffer[offset : offset + length])
        if readback:
            for attempt in range(2):
                actual = self.flash.read(offset, length)
                if actual == expected:
                    return {
                        "result": "PASS",
                        "verify_mode": "readback",
                        "bytes": length,
                    }
                if attempt == 0:
                    log.warning(
                        "verify readback mismatch at 0x%x..0x%x; retrying once",
                        offset,
                        offset + length,
                    )
                    time.sleep(0.05)
                    continue
                for i, (a, b) in enumerate(zip(actual, expected)):
                    if a != b:
                        raise VerificationError(
                            "verify readback mismatch at 0x{:x}: expected 0x{:02x}, "
                            "read 0x{:02x}".format(offset + i, b, a)
                        )
                raise VerificationError(
                    "verify readback length mismatch: expected {}, read {}".format(
                        length, len(actual)
                    )
                )
        init = True
        pos = 0
        blocks = 0
        while pos < length:
            n = min(16384, length - pos)
            expected_crc = xcrc32(expected[pos : pos + n])
            hw_crc = 0
            matched = False
            for attempt in range(3):
                hw_crc = self.flash.checksum(offset + pos, n, init)
                if hw_crc == expected_crc:
                    matched = True
                    break
                if attempt < 2:
                    log.warning(
                        "verify CRC mismatch at 0x%x (attempt %d/3): expected "
                        "0x%08x, device 0x%08x; retrying",
                        offset + pos,
                        attempt + 1,
                        expected_crc,
                        hw_crc,
                    )
                    time.sleep(0.05)
            init = False
            if not matched:
                raise VerificationError(
                    "verify CRC mismatch at 0x{:x}..0x{:x}: expected 0x{:08x}, "
                    "device CRC 0x{:08x}".format(
                        offset + pos,
                        offset + pos + n,
                        expected_crc,
                        hw_crc,
                    )
                )
            blocks += 1
            pos += n
            log.info(
                "verify %d/%d bytes (%.1f%%)",
                pos,
                length,
                100.0 * pos / length,
            )
        return {
            "result": "PASS",
            "verify_mode": "crc32",
            "bytes": length,
            "blocks": blocks,
        }

    def protect_flash(self):
        self.flash.disable_xip()
        self.flash.sr_protect(True)
        log.info("flash status-register protection enabled")

    def resume(self):
        self.debug.riscv_resume(reset=True)
        log.info("RISC-V hart resumed")

    def auto_write(
        self,
        prepared,
        chip_erase=False,
        verify=True,
        sr_protect=None,
        resume=True,
    ):
        self.require_supported_flash()
        if prepared.program_size <= 0:
            raise UsageError("refusing to write an empty image")
        if chip_erase:
            self.erase(chip=True)
        else:
            self.erase(
                chip=False,
                range_start=prepared.offset,
                range_end=prepared.offset + prepared.program_size,
            )
        self.program_image(prepared)
        if verify:
            self.verify_image(prepared, readback=False)
        if sr_protect is None:
            sr_protect = bool(self.inc.sr_protect)
        if sr_protect:
            self.protect_flash()
        if resume:
            self.resume()
        return {
            "result": "PASS",
            "bytes": prepared.program_size,
            "offset": prepared.offset,
            "flash_id": _hex32(self.flash_id),
            "crc32": _hex32(prepared.crc32),
            "verified": bool(verify),
            "resumed": bool(resume),
        }

    def close(self):
        if self._closed:
            return
        self._closed = True
        if self.handle is not None:
            try:
                self.handle.close()
            except Exception as exc:
                log.warning("closing FTDI handle failed: %s", exc)
            self.handle = None

    def __enter__(self):
        return self.open()

    def __exit__(self, exc_type, exc, tb):
        self.close()
