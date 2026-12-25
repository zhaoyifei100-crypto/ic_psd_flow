import unittest
from pathlib import Path

from gwriter.config import (
    KNOWN_512K_FLASH_IDS,
    FlashConfig,
    load_flash_configs,
    load_inc,
    select_flash_config,
)
from gwriter.errors import UsageError
from gwriter.image import iter_page_chunks, prepare_image, xcrc32


ROOT = Path(__file__).resolve().parent.parent


class ConfigTests(unittest.TestCase):
    def test_sample_inc_fullwidth_comma(self):
        cfg = load_inc(ROOT / "original" / "inc")
        self.assertFalse(cfg.sr_protect)
        self.assertTrue(cfg.fe2p)
        self.assertFalse(cfg.dual_partition)
        self.assertEqual(cfg.partition_size, 0)
        self.assertFalse(cfg.boot_from_p1)
        self.assertFalse(cfg.usb_path)
        self.assertFalse(cfg.force_default_flash)

    def test_trailing_fullwidth_comma_accepted(self):
        import tempfile

        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "inc"
            p.write_text("1，0，1，2，1，0，1，", encoding="utf-8")
            cfg = load_inc(p)
            self.assertTrue(cfg.sr_protect)
            self.assertFalse(cfg.fe2p)
            self.assertTrue(cfg.dual_partition)
            self.assertEqual(cfg.partition_size, 2)
            self.assertTrue(cfg.boot_from_p1)
            self.assertTrue(cfg.force_default_flash)

    def test_short_inc_rejected(self):
        import tempfile

        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "inc"
            p.write_text("0，1，0", encoding="utf-8")
            with self.assertRaises(UsageError):
                load_inc(p)

    def test_known_id_forces_512k_even_if_json_is_dirty(self):
        configs = load_flash_configs(ROOT / "artifacts" / "flash_config.json")
        # The shipped JSON has 19273576; the real GD25Q40 ID is 1261768.
        self.assertEqual(configs[0].flash_id, 19273576)
        sel = select_flash_config(1261768, configs)
        self.assertIsNotNone(sel)
        self.assertTrue(sel.known_id)
        self.assertFalse(sel.matched_config)
        self.assertEqual(sel.capacity, 524288)
        self.assertEqual(sel.config.flash_page_size, 256)
        for known in KNOWN_512K_FLASH_IDS:
            self.assertEqual(select_flash_config(known, configs).capacity, 524288)

    def test_unknown_flash_requires_force_default(self):
        configs = load_flash_configs(ROOT / "artifacts" / "flash_config.json")
        self.assertIsNone(select_flash_config(0x123456, configs))
        sel = select_flash_config(0x123456, configs, force_default=True)
        self.assertFalse(sel.known_id)
        self.assertEqual(sel.capacity, 524288)
        self.assertEqual(sel.config.flash_name, "default Flash")

    def test_matching_json_entry_is_used_for_unknown_id(self):
        cfg = FlashConfig(flash_name="custom", flash_id=0x123456, flash_size=1024,
                          flash_page_size=128, cmd_page_program=0x55)
        sel = select_flash_config(0x123456, [cfg])
        self.assertTrue(sel.matched_config)
        self.assertEqual(sel.capacity, 1024)
        self.assertEqual(sel.config.cmd_page_program, 0x55)


class CrcImageTests(unittest.TestCase):
    def test_crc_is_original_msb_first_no_xorout(self):
        # CRC-32/MPEG-2 check value for "123456789".
        self.assertEqual(xcrc32(b"123456789"), 0x0376E6E7)
        self.assertEqual(xcrc32(b""), 0xFFFFFFFF)
        self.assertEqual(xcrc32(b"123456789", 4), xcrc32(b"1234"))

    def test_header_shift_prepends_ff_4096(self):
        image = (
            b"\xaa\xaa\xaa\xaa"
            + b"\x22\x02\x11\x22\x33\x44"
            + b"\x55\x55\x55\x55"
            + b"payload"
        )
        prep = prepare_image(image, 65536)
        self.assertEqual(prep.program_shift, 4096)
        self.assertEqual(prep.program_size, len(image) + 4096)
        self.assertEqual(prep.buffer[:4096], b"\xff" * 4096)
        self.assertEqual(prep.buffer[4096 : 4096 + len(image)], image)

    def test_header_shift_disabled_or_nonzero_offset(self):
        image = (
            b"\xaa\xaa\xaa\xaa\x22\x02\x11\x22\x33\x44\x55\x55\x55\x55payload"
        )
        self.assertEqual(prepare_image(image, 65536, allow_header_shift=False).program_shift, 0)
        prep = prepare_image(image, 65536, offset=16)
        self.assertEqual(prep.program_shift, 0)
        self.assertEqual(prep.buffer[16 : 16 + len(image)], image)

    def test_truncation_and_ff_fill(self):
        prep = prepare_image(b"\x12" * 20, 16)
        self.assertEqual(prep.program_size, 16)
        self.assertTrue(prep.truncated)
        self.assertEqual(prep.buffer, b"\x12" * 16)

    def test_full_capacity_tagged_image_is_not_shifted(self):
        tag = b"\xaa\xaa\xaa\xaa\x22\x02\x11\x22\x33\x44\x55\x55\x55\x55"
        raw = tag + b"\0" * (65536 - len(tag))
        prep = prepare_image(raw, 65536)
        self.assertEqual(prep.program_size, 65536)
        self.assertEqual(prep.program_shift, 0)
        self.assertEqual(prep.buffer[: len(tag)], tag)

    def test_page_chunks_cover_and_never_cross(self):
        chunks = list(iter_page_chunks(250, 10000, 256, max_chunk=2048))
        self.assertEqual(chunks[0], (250, 6))
        self.assertEqual(chunks[-1][0] + chunks[-1][1], 10250)
        self.assertEqual(sum(n for _, n in chunks), 10000)
        for addr, n in chunks:
            self.assertLessEqual(n, 2048)
            # An unaligned chunk stops at the current page boundary.  An
            # aligned 2048-byte chunk is exactly eight whole pages.
            if addr % 256:
                self.assertEqual(addr // 256, (addr + n - 1) // 256)
            elif addr + n < 10250:
                self.assertEqual((addr + n) % 256, 0)
        aligned = list(iter_page_chunks(0, 5000, 256, 2048))
        self.assertEqual(aligned[0], (0, 2048))


if __name__ == "__main__":
    unittest.main()
