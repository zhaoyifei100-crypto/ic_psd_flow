import unittest
from unittest import mock

from gwriter.d2xx import DeviceInfo, FT_DEVICE_4232H
from gwriter.errors import UsageError
from gwriter.jtag import (
    JtagEngine,
    TAP_DRSHIFT,
    TAP_IDLE,
    TAP_IRSHIFT,
    TAP_RESET,
)


def make_device(typ=FT_DEVICE_4232H):
    return DeviceInfo(0, 0, typ, 0x04036011, 0, "AD8B2NFN", "FT4232H")


class FakeHandle:
    def __init__(self):
        self.writes = []
        self.rx = bytearray()

    def write_all(self, data):
        data = bytes(data)
        self.writes.append(data)
        if data == b"\xaa":
            self.rx.extend(b"\xfa\xaa")
        elif data == b"\xab":
            self.rx.extend(b"\xfa\xab")

    def read_exact(self, count, timeout_ms=1000):
        out = bytes(self.rx[:count])
        del self.rx[:count]
        return out

    def drain_rx(self):
        out = bytes(self.rx)
        self.rx.clear()
        return out

    def reset(self):
        pass

    def purge(self, mask):
        pass

    def set_usb_parameters(self, a, b):
        pass

    def set_chars(self, *a):
        pass

    def set_timeouts(self, *a):
        pass

    def set_latency(self, n):
        pass

    def set_bitmode(self, mask, mode):
        pass


def raw_bit_scan_engine():
    eng = JtagEngine(FakeHandle(), make_device())
    eng._drain_input = lambda: None
    eng._write_raw = lambda data: None
    return eng


class JtagByteTests(unittest.TestCase):
    def test_tck_tms_out_and_in_encoding(self):
        eng = raw_bit_scan_engine()
        eng.tck_tms_out(1, 1)
        eng.tck_tms_out(0, 0)
        eng.tck_tms_in()
        eng.tck_tms_in_ignore(0)
        eng.tck_tms_in_ignore(1)
        self.assertEqual(
            bytes(eng.out_buffer),
            b"\x80\x03\x53\x80\x00\x53\x80\x00\x51\x22\x00\x80\x00\x51\x80\x01\x51",
        )
        self.assertEqual(eng.pop_idx, 1)

    def test_legacy_2232_duplicates_tms_high_writes(self):
        info = DeviceInfo(0, 0, 4, 0, 0, "OLD", "FT2232C")
        eng = JtagEngine(FakeHandle(), info)
        eng.tck_tms_out(1, 1)
        self.assertEqual(bytes(eng.out_buffer), b"\x80\x03\x53\x80\x03\x53")
        self.assertEqual(eng.batch_size, 12)

    def test_idle_then_dr_scan_is_lsb_first(self):
        eng = raw_bit_scan_engine()
        # Avoid needing a physical target: force idle->IRSHIFT, inspect bytes.
        eng.cur_tap_state = TAP_IDLE
        eng.jtag_idle(0)
        eng.jtag_scan(False, 3, b"\x01", 1)
        data = bytes(eng.out_buffer)
        self.assertTrue(data.startswith(b"\x80\x02\x53"))
        self.assertIn(b"\x80\x00\x51\x22\x00", data)
        self.assertEqual(eng.pop_idx, 1)

    def test_idcode_parses_lsb_first_bits(self):
        eng = raw_bit_scan_engine()
        eng.cur_tap_state = TAP_IDLE
        expected = 0x10001
        rx = bytes((expected >> i) & 1 for i in range(32))
        eng._read_exact = lambda count, timeout_ms=1000: rx[:count]
        self.assertEqual(eng.read_idcode(), expected)
        self.assertEqual(eng.cur_tap_state, TAP_IDLE)
        # IR scan + DR scan bytes are queued for the one execute call.
        self.assertEqual(eng.pop_idx, 0)

    def test_initialize_emits_original_setup_sequence(self):
        h = FakeHandle()
        eng = JtagEngine(h, make_device(), 1_000_000)
        eng.initialize()
        self.assertTrue(h.writes[0] == b"\x84")
        self.assertIn(b"\xaa", h.writes)
        self.assertIn(b"\xab", h.writes)
        self.assertIn(b"\x85", h.writes)
        self.assertIn(b"\x86\x05\x00", h.writes)  # 6MHz/1MHz - 1 = 5
        self.assertTrue(h.writes[-1] == b"\x8c")
        self.assertIn(b"\x80\x89\xfb", h.writes)

    def test_reset_payload_is_flat_byte_stream(self):
        h = FakeHandle()
        eng = JtagEngine(h, make_device())
        eng.jtag_reset()
        self.assertEqual(len(h.writes), 1)
        self.assertEqual(len(h.writes[0]), 156)  # (10 + 42) * 3
        self.assertEqual(h.writes[0][:3], b"\x80\x00\x53")
        self.assertEqual(eng.cur_tap_state, TAP_RESET)

    def test_clock_bounds(self):
        with self.assertRaises(UsageError):
            JtagEngine(FakeHandle(), make_device(), 10)
        with self.assertRaises(UsageError):
            JtagEngine(FakeHandle(), make_device(), 6_000_001)
        eng = JtagEngine(FakeHandle(), make_device(), 100_000)
        self.assertEqual(eng.batch_size, 24)

    def test_read_gpio_matches_original_opcodes(self):
        eng = raw_bit_scan_engine()
        writes = []
        eng._write_raw = writes.append
        eng._read_exact = lambda count, timeout_ms=1000: b"\x01"
        self.assertEqual(eng.read_gpio(), 1)
        self.assertEqual(writes, [b"\x83\x87"])

    def test_swapped_tck_tms_output_swaps_bits_0_and_1(self):
        eng = JtagEngine(FakeHandle(), make_device(), swap=True)
        eng.tck_tms_out(1, 0)
        eng.tck_tms_out(0, 1)
        self.assertEqual(
            bytes(eng.out_buffer), b"\x80\x02\x53\x80\x01\x53"
        )

    def test_swapped_gpio_read_sequence_uses_ad0_as_tmsc_input(self):
        eng = JtagEngine(FakeHandle(), make_device(), swap=True)
        eng.tck_tms_in()
        self.assertEqual(
            bytes(eng.out_buffer),
            b"\x80\x00\x52\x81\x80\x02\x52\x80\x00\x52\x87",
        )
        self.assertEqual(eng.pop_idx, 1)
        eng2 = JtagEngine(FakeHandle(), make_device(), swap=True)
        eng2.tck_tms_in_ignore(1)
        eng2.tck_tms_in_ignore(0)
        self.assertEqual(bytes(eng2.out_buffer), b"\x80\x02\x52\x80\x00\x52")

    def test_normal_wires_gpio_sample_path_for_validation(self):
        eng = JtagEngine(
            FakeHandle(), make_device(), swap=False, gpio_read=True
        )
        eng.tck_tms_in()
        self.assertEqual(
            bytes(eng.out_buffer),
            b"\x80\x00\x51\x81\x80\x01\x51\x80\x00\x51\x87",
        )
        # Sample mask is AD1 (bit1) in this test mode, AD0 when swapped.
        eng.out_buffer[:] = b"\x80"
        eng.push_idx = 1
        eng.pop_idx = 1
        eng._drain_input = lambda: None
        eng._write_raw = lambda data: None
        eng._read_exact = lambda count, timeout_ms=1000: b"\x03"
        self.assertEqual(eng.jtag_execute_queue(), [1])
        eng2 = JtagEngine(FakeHandle(), make_device(), swap=True)
        eng2.out_buffer[:] = b"\x80"
        eng2.push_idx = 1
        eng2.pop_idx = 1
        eng2._drain_input = lambda: None
        eng2._write_raw = lambda data: None
        eng2._read_exact = lambda count, timeout_ms=1000: b"\x01"
        self.assertEqual(eng2.jtag_execute_queue(), [1])


if __name__ == "__main__":
    unittest.main()
