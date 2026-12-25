import unittest
from unittest.mock import MagicMock

from gwriter.jtag import SCAN_IO, SCAN_OUT
from gwriter.riscv import DmiOp, DmiStatus, RiscvDebug


class DummyJtag:
    def __init__(self):
        self.batch_size = 24
        self.dr_calls = []
        self.ir_calls = []
        self.idle_calls = []

    def queue_dr(self, value, bits, scan_type=SCAN_IO):
        self.dr_calls.append((value, bits, scan_type))

    def queue_ir(self, value, bits=5):
        self.ir_calls.append((value, bits))

    def jtag_idle(self, cycles):
        self.idle_calls.append(cycles)


class RiscvLogicTests(unittest.TestCase):
    def setUp(self):
        self.jtag = DummyJtag()
        self.r = RiscvDebug(self.jtag)

    def test_dmi_status_values_match_riscv_debug_spec(self):
        self.assertEqual(int(DmiStatus.SUCCESS), 0)
        self.assertEqual(int(DmiStatus.FAILED), 2)
        self.assertEqual(int(DmiStatus.BUSY), 3)

    def test_instruction_encodings(self):
        r = self.r
        self.assertEqual(r.ebreak(), 0x00100073)
        self.assertEqual(r.fence_i(), 0x0000100F)
        self.assertEqual(r.fence(), 0x0000000F)
        self.assertEqual(r.lb(4104, 4104, 0), 0x00040403)
        self.assertEqual(r.lw(4105, 4104, 0), 0x00042483)
        self.assertEqual(r.addi(4104, 4104, 1), 0x00140413)
        self.assertEqual(r.sw(4105, 4104, 0), 0x00942023)
        self.assertEqual(r.sw(4105, 4104, 4), 0x00942223)
        self.assertEqual(r.jal(1, 4), 0x004000EF)

    def test_hartsel_and_access_memory_command(self):
        r = self.r
        self.assertEqual(r.set_hartsel(0, 0), 0)
        self.assertEqual(r.set_hartsel(0, 1), 0x00010000)
        self.assertEqual(r.set_hartsel(0, 1024), 0x00000040)
        self.assertEqual(r.access_memory_command(4, False, True, False), 0x02480000)
        self.assertEqual(r.access_memory_command(2, True, False, True), 0x02A10000)

    def test_batch_write_emits_write_then_nop_response_scan(self):
        r = self.r
        r._dmi_add_batch_write(0x16, 0x12345678)
        self.assertEqual(len(self.jtag.dr_calls), 2)
        first, bits1, kind1 = self.jtag.dr_calls[0]
        second, bits2, kind2 = self.jtag.dr_calls[1]
        self.assertEqual((bits1, kind1), (41, SCAN_OUT))
        self.assertEqual((bits2, kind2), (41, SCAN_IO))
        self.assertEqual(first & 3, DmiOp.WRITE)
        self.assertEqual((first >> 2) & 0xFFFFFFFF, 0x12345678)
        self.assertEqual(first >> 34, 0x16)
        self.assertEqual(second & 3, 0)
        self.assertEqual(second >> 34, 0x16)
        # Two DMI scans * (busy idle + execute delay).
        self.assertEqual(self.jtag.idle_calls, [7, 7, 7, 7])

    def test_batch_read_emits_read_then_response_scan(self):
        r = self.r
        r._dmi_add_batch_read(0x04)
        self.assertEqual(len(self.jtag.dr_calls), 2)
        first, _, kind1 = self.jtag.dr_calls[0]
        second, _, kind2 = self.jtag.dr_calls[1]
        self.assertEqual(kind1, SCAN_OUT)
        self.assertEqual(kind2, SCAN_IO)
        self.assertEqual(first & 3, DmiOp.READ)
        self.assertEqual(first >> 34, 4)
        self.assertEqual(second & 3, 0)
        self.assertEqual(second >> 34, 4)

    def test_program_buffer_overflow_detected(self):
        r = self.r
        r.total = 0
        r.progbufsize = 2
        r.init_program()
        r.program_fence_i()
        r.program_fence()
        self.assertEqual(r.program_ebreak(), 0)
        r.program_fence_i()  # original allows count == progbufsize + 1
        with self.assertRaises(Exception):
            r.program_fence_i()

    def test_abstract_command_postincrement_bits_are_distinct(self):
        r = self.r
        r.progbufsize = 16
        r.execute_abstract_command = MagicMock()
        r.riscv_execute_debug_buffer()
        self.assertEqual(r.execute_abstract_command.call_args.args[0], 0x241000)

        r.execute_abstract_command.reset_mock()
        r.register_read_abstract = MagicMock(return_value=0)
        r.register_write_abstract = MagicMock()
        r.write_abstract_arg = MagicMock()
        r.riscv_program_write = MagicMock()
        r.read_memory_progbuf_one(0x80000000, 4, bytearray(4))
        self.assertEqual(r.execute_abstract_command.call_args.args[0], 0x271008)

        r.execute_abstract_command.reset_mock()
        r.register_write_abstract = MagicMock()
        r.register_read_abstract = MagicMock(return_value=0x12345678)
        buf = bytearray(4)
        r._read_memory_progbuf_inner(0x80000000, 4, 1, buf, 4)
        self.assertEqual(r.execute_abstract_command.call_args.args[0], 0x261009)
        self.assertEqual(bytes(buf), b"\x78\x56\x34\x12")


if __name__ == "__main__":
    unittest.main()
