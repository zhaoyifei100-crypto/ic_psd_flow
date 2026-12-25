"""SiFive SPI-controller / SPI NOR operations from riscv.cs."""

from __future__ import annotations

import enum
import logging
import time
from pathlib import Path

from .config import (
    KNOWN_512K_FLASH_IDS,
    FlashConfig,
    default_flash_config,
)
from .errors import ProtocolError, VerificationError


log = logging.getLogger(__name__)


class FlashCmd(enum.IntEnum):
    WR_EN = 0
    WR_DIS = 1
    WR_SR_EN = 2
    RD_SR_1 = 3
    RD_SR_2 = 4
    RD_SR_3 = 5
    WR_SR_1 = 6
    WR_SR_2 = 7
    WR_SR_3 = 8
    WR_SR_12 = 9
    RD_DATA = 10
    FAST_RD = 11
    DUAL_OUT_FAST_RD = 12
    DUAL_IO_FAST_RD = 13
    QUAD_OUT_FAST_RD = 14
    QUAD_IO_FAST_RD = 15
    QUAD_IO_WORD_FAST_RD = 16
    PAGE_PROGRAM = 17
    QUAD_PAGE_PROGRAM = 18
    FAST_PAGE_PROGRAM = 19
    SECTOR_ERASE = 20
    BLOCK_ERASE_32K = 21
    BLOCK_ERASE_64K = 22
    CHIP_ERASE = 23
    RESET_EN = 24
    RESET = 25
    SET_BURST_WITH_WRAP = 26
    PROGRAM_ERASE_SUSPEND = 27
    PROGRAM_ERASE_RESUME = 28
    RELEASE_PWR_DOWN = 29
    ENTER_PWR_DOWN = 30
    DEVICE_ID = 31
    DEVICE_DUAL_ID = 32
    DEVICE_QUAD_ID = 33
    RD_ID = 34
    RD_UNIQUE_ID = 35
    HIGH_PERFORMANCE_MODE = 36


# From riscv.cs flash_sr_protect(): note 1258078 (0x13325e) is deliberately
# absent there, exactly as in the Windows source.
_SR_PROTECT_SECOND_BYTE_IDS = {
    1261768,
    1269893,
    1269854,
    1261600,
    1269939,
}

SPI_BASE = 0x10004000
XIP_BASE = 0x20000000
SRAM_BASE = 0x80000000
STAGING_BASE = 0x80008000


class FlashController:
    def __init__(self, debug, config=None, artifacts_dir=None):
        self.dev = debug
        self.config = config or default_flash_config()
        self.flash_id = 0
        self.flash_sr = 0
        self.program_buff = bytearray(524288)
        self.flash_hex = bytearray()
        if artifacts_dir is None:
            artifacts_dir = Path(__file__).resolve().parent.parent / "artifacts"
        self.artifacts_dir = Path(artifacts_dir)

    def set_config(self, config, flash_id):
        self.config = config
        self.flash_id = int(flash_id) & 0xFFFFFFFF

    def _known(self):
        return int(self.flash_id) in KNOWN_512K_FLASH_IDS

    def command(self, cmd_type):
        cmd_type = FlashCmd(cmd_type)
        if cmd_type == FlashCmd.RD_ID:
            return 0x9F
        if self._known():
            table = {
                FlashCmd.WR_EN: 6,
                FlashCmd.WR_DIS: 4,
                FlashCmd.WR_SR_EN: 0x50,
                FlashCmd.RD_SR_1: 5,
                FlashCmd.RD_SR_2: 0x35,
                FlashCmd.WR_SR_12: 1,
                FlashCmd.PAGE_PROGRAM: 2,
                FlashCmd.SECTOR_ERASE: 0x20,
                FlashCmd.BLOCK_ERASE_64K: 0xD8,
                FlashCmd.CHIP_ERASE: 0xC7,
            }
            value = table.get(cmd_type, 0)
        else:
            cfg = self.config
            table = {
                FlashCmd.WR_EN: cfg.cmd_wr_en,
                FlashCmd.WR_DIS: cfg.cmd_wr_dis,
                FlashCmd.WR_SR_EN: cfg.cmd_wr_sr_en,
                FlashCmd.RD_SR_1: cfg.cmd_rd_sr,
                FlashCmd.RD_SR_2: 0x35,
                FlashCmd.WR_SR_12: cfg.cmd_wr_sr,
                FlashCmd.PAGE_PROGRAM: cfg.cmd_page_program,
                FlashCmd.SECTOR_ERASE: cfg.cmd_sector_erase,
                FlashCmd.BLOCK_ERASE_64K: 0xD8,
                FlashCmd.CHIP_ERASE: cfg.cmd_chip_erase,
            }
            value = table.get(cmd_type, 0)
        if value == 0:
            log.warning("no flash command implemented for %s", cmd_type.name)
        return int(value) & 0xFF

    # --------------------------------------------------------- SPI controller
    def read_reg(self, address):
        buf = bytearray(4)
        self.dev.read_memory_progbuf(
            (int(address) | SPI_BASE) & 0xFFFFFFFF, 4, 1, buf, 0
        )
        return int.from_bytes(buf, "little")

    def write_reg(self, address, value):
        data = int(value & 0xFFFFFFFF).to_bytes(4, "little")
        self.dev.write_memory_programbuf(
            (int(address) | SPI_BASE) & 0xFFFFFFFF, 4, 1, data
        )

    def disable_xip(self):
        fctrl = self.read_reg(0x60)
        self.write_reg(0x60, fctrl & ~1)

    def enable_xip(self):
        fctrl = self.read_reg(0x60)
        self.write_reg(0x60, fctrl | 1)

    def set_dir(self, output):
        fmt = self.read_reg(0x40)
        value = 1 if output else 0
        self.write_reg(0x40, (fmt & ~(1 << 3)) | (value << 3))

    def txwm_wait(self):
        start = time.monotonic()
        while True:
            ip = self.read_reg(0x74)
            if ip & 1:
                return
            if _elapsed_ms(start) > 1000:
                raise ProtocolError("flash TX watermark wait timeout")

    def tx(self, value):
        start = time.monotonic()
        while True:
            status = self.read_reg(0x7C)
            if (status & 0x10) == 0:
                break
            if _elapsed_ms(start) > 1000:
                raise ProtocolError("flash TX FIFO full timeout")
        self.write_reg(0x48, int(value) & 0xFF)

    def rx(self):
        start = time.monotonic()
        while True:
            status = self.read_reg(0x7C)
            if (status & 0x20) == 0:
                break
            if _elapsed_ms(start) > 1000:
                raise ProtocolError("flash RX FIFO empty timeout")
        return self.read_reg(0x4C) & 0xFF

    def cs_hold(self):
        self.write_reg(0x18, 2)

    def cs_release(self):
        self.write_reg(0x18, 0)

    def wait_idle(self, timeout_ms):
        self.set_dir(False)
        self.write_reg(0x18, 2)
        start = time.monotonic()
        self.tx(self.command(FlashCmd.RD_SR_1))
        self.rx()
        while True:
            self.tx(0)
            value = self.rx()
            if (value & 1) == 0:
                break
            if _elapsed_ms(start) >= timeout_ms:
                raise ProtocolError(
                    "flash device remained busy for {} ms".format(timeout_ms)
                )
        self.write_reg(0x18, 0)
        self.set_dir(True)

    # ---------------------------------------------------------- erase commands
    def _write_enable_prefix(self):
        self.tx(self.command(FlashCmd.WR_EN))
        self.txwm_wait()
        self.write_reg(0x18, 2)

    def sector_erase(self, sector):
        self.tx(self.command(FlashCmd.WR_EN))
        self.txwm_wait()
        self.write_reg(0x18, 2)
        self.tx(self.command(FlashCmd.SECTOR_ERASE))
        address = (4096 * int(sector)) & 0xFFFFFFFF
        self.tx((address >> 16) & 0xFF)
        self.tx((address >> 8) & 0xFF)
        self.tx(address & 0xFF)
        self.txwm_wait()
        self.write_reg(0x18, 0)
        self.wait_idle(1000)

    def block64_erase(self, block):
        self.tx(self.command(FlashCmd.WR_EN))
        self.txwm_wait()
        self.write_reg(0x18, 2)
        self.tx(self.command(FlashCmd.BLOCK_ERASE_64K))
        address = (65536 * int(block)) & 0xFFFFFFFF
        self.tx((address >> 16) & 0xFF)
        self.tx((address >> 8) & 0xFF)
        self.tx(address & 0xFF)
        self.txwm_wait()
        self.write_reg(0x18, 0)
        self.wait_idle(3000)

    def chip_erase(self):
        self.tx(self.command(FlashCmd.WR_EN))
        self.txwm_wait()
        self.write_reg(0x18, 2)
        self.tx(self.command(FlashCmd.CHIP_ERASE))
        self.txwm_wait()
        self.write_reg(0x18, 0)
        self.wait_idle(3000)

    def erase_blocks(self, first, last):
        for block in range(int(first), int(last) + 1):
            self.block64_erase(block)

    # ---------------------------------------------------------- status / ID
    def read_sr_1(self):
        self.txwm_wait()
        self.set_dir(False)
        self.write_reg(0x18, 2)
        self.tx(self.command(FlashCmd.RD_SR_1))
        self.rx()
        self.tx(0)
        value = self.rx()
        self.write_reg(0x18, 0)
        self.set_dir(True)
        return value

    def read_sr_2(self):
        self.txwm_wait()
        self.set_dir(False)
        self.write_reg(0x18, 2)
        self.tx(self.command(FlashCmd.RD_SR_2))
        self.rx()
        self.tx(0)
        value = self.rx()
        self.write_reg(0x18, 0)
        self.set_dir(True)
        return value

    def read_sr(self):
        low = self.read_sr_1()
        high = self.read_sr_2()
        self.flash_sr = low | (high << 8)
        return self.flash_sr

    def sr_protect(self, enable):
        self.tx(self.command(FlashCmd.WR_EN))
        self.tx(self.command(FlashCmd.WR_SR_EN))
        self.write_reg(0x18, 2)
        self.tx(self.command(FlashCmd.WR_SR_12))
        self.tx(124 if enable else 0)
        if int(self.flash_id) in _SR_PROTECT_SECOND_BYTE_IDS:
            self.tx((self.flash_sr >> 8) & 0xFF if enable else 0)
        elif self.config.flash_sr_bytes > 1:
            self.tx((self.flash_sr >> 8) & 0xFF)
        self.txwm_wait()
        self.write_reg(0x18, 0)
        self.wait_idle(1000)

    def read_id(self):
        # The original sends 0x9F plus three dummy bytes and reads four bytes
        # back; the first received byte is discarded and the next three are
        # assembled little-endian (0x1340C8 for a GD25Q40).  This order is
        # retained verbatim; see riscv.cs flash_read_id().
        self.write_reg(0x50, 1)
        self.txwm_wait()
        self.set_dir(False)
        self.write_reg(0x18, 2)
        self.tx(self.command(FlashCmd.RD_ID))
        self.tx(0)
        self.tx(0)
        self.tx(0)
        self.rx()
        value = self.rx()
        value |= self.rx() << 8
        value |= self.rx() << 16
        self.write_reg(0x18, 0)
        self.set_dir(True)
        self.flash_id = value & 0xFFFFFFFF
        return self.flash_id

    # ------------------------------------------------------ program / verify
    def checksum(self, offset, length, init):
        log.debug(
            "flash checksum: 0x%08X..0x%08X",
            offset,
            offset + length,
        )
        # The CRC program reads from the 0x20000000 XIP window.  Unlike
        # flash_read(), the original flash_checksum() did not enable XIP
        # itself; without it the algorithm CRC'd non-flash bus contents.
        was_xip = bool(self.read_reg(0x60) & 1)
        if not was_xip:
            self.enable_xip()
        try:
            return self._checksum_xip(offset, length, init)
        finally:
            if not was_xip:
                self.disable_xip()

    def _checksum_xip(self, offset, length, init):
        self.write_reg(0x50, 0)
        if init:
            blob = (self.artifacts_dir / "crc_program_tbl.bin").read_bytes()
            if len(blob) != 1100:
                raise ProtocolError(
                    "crc_program_tbl.bin should be 1100 bytes, got {}".format(len(blob))
                )
            self.dev.write_memory_programbuf(
                SRAM_BASE, 4, len(blob) // 4, blob
            )
        params = [
            (int(offset) | XIP_BASE) & 0xFFFFFFFF,
            int(length) & 0xFFFFFFFF,
        ]
        timeout_ms = max(100, int(20.0 * (float(length) / 1024.0)))
        self.dev.run_algorithm(SRAM_BASE, params, timeout_ms, True)
        return self.dev.register_read_abstract(self.dev.GPR_A0)

    def program(self, offset, length, init):
        """Low-level program using the SRAM algorithm (data in program_buff)."""

        offset = int(offset) & 0xFFFFFFFF
        length = int(length) & 0xFFFFFFFF
        log.debug(
            "flash program: 0x%08X..0x%08X (init=%s)",
            offset,
            offset + length,
            init,
        )
        if init:
            blob = (self.artifacts_dir / "nuclei_program_tbl.bin").read_bytes()
            if len(blob) != 1068:
                raise ProtocolError(
                    "nuclei_program_tbl.bin should be 1068 bytes, got {}".format(
                        len(blob)
                    )
                )
            self.dev.write_memory_programbuf(
                SRAM_BASE, 4, len(blob) // 4, blob
            )
        page_size = 256 if self._known() else int(self.config.flash_page_size)
        if page_size <= 0:
            raise ProtocolError("invalid flash page size {}".format(page_size))
        cnt = length
        cur_offset = offset
        while cnt > 0:
            cur_cnt = min(2048, cnt)
            params = [
                SPI_BASE,
                page_size,
                STAGING_BASE,
                (cur_offset | XIP_BASE) & 0xFFFFFFFF,
                cur_cnt,
                self.command(FlashCmd.PAGE_PROGRAM),
            ]
            end = cur_offset + cur_cnt
            chunk = bytearray(
                self.program_buff[cur_offset:end]
                if end <= len(self.program_buff)
                else bytes(cur_cnt)
            )
            if len(chunk) < cur_cnt:
                chunk.extend(b"\xFF" * (cur_cnt - len(chunk)))
            # write_memory_programbuf transfers whole 32-bit words.  Pad the
            # staging copy to a word boundary; the algorithm still receives
            # the exact cur_cnt byte length in a4.
            if len(chunk) % 4:
                chunk.extend(b"\xFF" * (4 - len(chunk) % 4))
            self.dev.write_memory_programbuf(
                STAGING_BASE, 4, len(chunk) // 4, bytes(chunk)
            )
            timeout_ms = max(100, int(cur_cnt))
            self.dev.run_algorithm(SRAM_BASE, params, timeout_ms, True)
            cnt -= cur_cnt
            cur_offset += cur_cnt

    def read(self, offset, length):
        offset = int(offset)
        length = int(length)
        if offset < 0 or length < 0:
            raise ProtocolError("negative flash read offset/length")
        if length == 0:
            return b""
        aligned_start = offset & ~3
        aligned_end = (offset + length + 3) & ~3
        nwords = (aligned_end - aligned_start) // 4
        was_xip = bool(self.read_reg(0x60) & 1)
        if not was_xip:
            self.enable_xip()
        try:
            buf = bytearray(nwords * 4)
            self.dev.read_memory_progbuf(
                (XIP_BASE + aligned_start) & 0xFFFFFFFF,
                4,
                nwords,
                buf,
                4,
            )
            data = bytes(buf)[offset - aligned_start : offset - aligned_start + length]
        finally:
            if not was_xip:
                self.disable_xip()
        return data


def _elapsed_ms(start):
    return (time.monotonic() - start) * 1000.0
