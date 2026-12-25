import unittest
from unittest.mock import MagicMock

from gwriter.config import default_flash_config
from gwriter.flash import FlashCmd, FlashController, SPI_BASE, XIP_BASE


def make_controller(flash_id=1261768):
    dev = MagicMock()
    dev.GPR_A0 = 0x100A
    fc = FlashController(dev)
    fc.set_config(default_flash_config(flash_id), flash_id)
    return fc, dev


class FlashCommandTests(unittest.TestCase):
    def test_known_id_uses_hardcoded_commands(self):
        fc, _ = make_controller(1261768)
        self.assertEqual(fc.command(FlashCmd.RD_ID), 0x9F)
        self.assertEqual(fc.command(FlashCmd.WR_EN), 0x06)
        self.assertEqual(fc.command(FlashCmd.WR_SR_EN), 0x50)
        self.assertEqual(fc.command(FlashCmd.RD_SR_1), 0x05)
        self.assertEqual(fc.command(FlashCmd.RD_SR_2), 0x35)
        self.assertEqual(fc.command(FlashCmd.PAGE_PROGRAM), 0x02)
        self.assertEqual(fc.command(FlashCmd.SECTOR_ERASE), 0x20)
        self.assertEqual(fc.command(FlashCmd.BLOCK_ERASE_64K), 0xD8)
        self.assertEqual(fc.command(FlashCmd.CHIP_ERASE), 0xC7)
        # Not implemented in the original, even for known parts.
        self.assertEqual(fc.command(FlashCmd.QUAD_PAGE_PROGRAM), 0)

    def test_unknown_id_uses_json_fields(self):
        cfg = default_flash_config(0x123456)
        cfg.cmd_page_program = 0x55
        cfg.cmd_sector_erase = 0x66
        cfg.cmd_chip_erase = 0x77
        fc, _ = make_controller(0x123456)
        fc.set_config(cfg, 0x123456)
        self.assertEqual(fc.command(FlashCmd.PAGE_PROGRAM), 0x55)
        self.assertEqual(fc.command(FlashCmd.SECTOR_ERASE), 0x66)
        self.assertEqual(fc.command(FlashCmd.CHIP_ERASE), 0x77)
        self.assertEqual(fc.command(FlashCmd.RD_SR_2), 0x35)


class FlashTransactionTests(unittest.TestCase):
    def test_read_id_consumes_four_bytes_first_discarded(self):
        fc, _ = make_controller(1261768)
        calls = []
        rx_values = iter([0x00, 0xC8, 0x40, 0x13])
        fc.txwm_wait = lambda: None
        fc.set_dir = lambda flag: calls.append(("dir", flag))
        fc.write_reg = lambda address, value: calls.append(("reg", address, value))
        fc.tx = lambda value: calls.append(("tx", value))
        fc.rx = lambda: (calls.append(("rx", None)) or next(rx_values))
        self.assertEqual(fc.read_id(), 0x1340C8)
        self.assertEqual(sum(1 for c in calls if c[0] == "rx"), 4)
        self.assertEqual(sum(1 for c in calls if c[0] == "tx"), 4)

    def test_read_handles_unaligned_range_and_restores_xip(self):
        fc, dev = make_controller(1261768)
        memory = bytes(range(64))
        state = {"fctrl": 0}

        def read_mem(address, size, cnt, buf, increment):
            if address == SPI_BASE + 0x60:
                data = state["fctrl"].to_bytes(4, "little")
                buf[:] = data
            elif address >= XIP_BASE:
                start = address - XIP_BASE
                chunk = memory[start : start + size * cnt]
                buf[: len(chunk)] = chunk
            else:
                buf[:] = b"\0" * len(buf)

        def write_mem(address, size, cnt, buf):
            if address == SPI_BASE + 0x60:
                state["fctrl"] = int.from_bytes(bytes(buf), "little")

        dev.read_memory_progbuf.side_effect = read_mem
        dev.write_memory_programbuf.side_effect = write_mem
        data = fc.read(1, 6)
        self.assertEqual(data, memory[1:7])
        # XIP was off before and must be restored off afterwards.
        self.assertEqual(state["fctrl"] & 1, 0)
        dev.read_memory_progbuf.assert_any_call(
            XIP_BASE, 4, 2, unittest.mock.ANY, 4
        )

    def test_low_level_program_stages_padded_words_and_exact_lengths(self):
        fc, dev = make_controller(1261768)
        fc.program_buff[:5] = b"abcde"
        fc.program(0, 5, True)
        # First call writes the 1068-byte algorithm (267 words).
        first = dev.write_memory_programbuf.call_args_list[0]
        self.assertEqual(first.args[0], 0x80000000)
        self.assertEqual(first.args[1:3], (4, 267))
        # Second call writes the staged data padded to 32 bits.
        second = dev.write_memory_programbuf.call_args_list[1]
        self.assertEqual(second.args[0], 0x80008000)
        self.assertEqual(second.args[2], 2)
        self.assertEqual(bytes(second.args[3]), b"abcde\xff\xff\xff")
        params = dev.run_algorithm.call_args.args[1]
        self.assertEqual(params[0], SPI_BASE)
        self.assertEqual(params[1], 256)
        self.assertEqual(params[2], 0x80008000)
        self.assertEqual(params[3], XIP_BASE)
        self.assertEqual(params[4], 5)
        self.assertEqual(params[5], 2)

    def test_checksum_loads_blob_and_reads_a0(self):
        fc, dev = make_controller(1261768)
        dev.register_read_abstract.return_value = 0x12345678
        xip_calls = []
        fc.read_reg = lambda address: 0
        fc.enable_xip = lambda: xip_calls.append("enable")
        fc.disable_xip = lambda: xip_calls.append("disable")
        value = fc.checksum(0x100, 16384, True)
        self.assertEqual(value, 0x12345678)
        self.assertEqual(xip_calls, ["enable", "disable"])
        call = dev.write_memory_programbuf.call_args
        self.assertEqual(call.args[0:3], (0x80000000, 4, 275))
        args = dev.run_algorithm.call_args
        self.assertEqual(args.args[0], 0x80000000)
        self.assertEqual(args.args[1], [XIP_BASE | 0x100, 16384])
        dev.register_read_abstract.assert_called_with(0x100A)


if __name__ == "__main__":
    unittest.main()
