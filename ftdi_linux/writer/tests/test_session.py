import unittest
from unittest import mock

from gwriter.d2xx import DeviceInfo, FT_DEVICE_4232H
from gwriter.errors import ProtocolError, VerificationError
from gwriter.image import prepare_image, xcrc32
from gwriter.session import WriterSession, looks_like_riscv_dtm


class DummyFlash:
    def __init__(self, data):
        self.data = bytearray(data)
        self.init_calls = []

    def checksum(self, offset, length, init):
        self.init_calls.append(bool(init))
        return xcrc32(self.data[offset : offset + length])

    def read(self, offset, length):
        return bytes(self.data[offset : offset + length])


class SessionTests(unittest.TestCase):
    def test_riscv_dtm_signature_plausibility(self):
        self.assertTrue(looks_like_riscv_dtm(0x12000A6D, 0x7071))
        self.assertFalse(looks_like_riscv_dtm(0xFFFFFFFF, 0x7071))
        self.assertFalse(looks_like_riscv_dtm(0x12000A6C, 0x7071))
        self.assertFalse(looks_like_riscv_dtm(0x12000A6D, 0x0000))

    def test_auto_mdix_falls_back_from_normal_to_swapped(self):
        session = WriterSession.__new__(WriterSession)
        session.jtag_swap = "auto"
        session.swap_active = False
        session.jtag = mock.MagicMock()
        session._probe_target = mock.MagicMock(
            side_effect=[ProtocolError("normal failed"), None]
        )
        session._detect_and_probe_target([])
        self.assertEqual(
            session.jtag.set_swap.call_args_list,
            [mock.call(False), mock.call(True)],
        )
        self.assertTrue(session.swap_active)
        self.assertEqual(session._probe_target.call_count, 2)

    def test_forced_normal_does_not_try_swapped(self):
        session = WriterSession.__new__(WriterSession)
        session.jtag_swap = "off"
        session.swap_active = False
        session.jtag = mock.MagicMock()
        session._probe_target = mock.MagicMock(side_effect=ProtocolError("bad"))
        with self.assertRaises(ProtocolError) as cm:
            session._detect_and_probe_target([])
        self.assertIn("forced normal", str(cm.exception))
        self.assertEqual(session.jtag.set_swap.call_args_list, [mock.call(False)])

    def test_failed_open_after_d2xx_handle_is_acquired_closes_it(self):
        info = DeviceInfo(
            0, 0, FT_DEVICE_4232H, 0x04036011, 0x123, "SN1", "FT4232H"
        )
        fake_handle = mock.MagicMock()
        fake_lib = mock.MagicMock()
        fake_lib.list_devices.return_value = [info]
        fake_lib.open_index.return_value = fake_handle

        class FailingJtag:
            def __init__(self, *args, **kwargs):
                raise ProtocolError("MPSSE sync failed")

        with mock.patch("gwriter.session.D2XXLibrary", return_value=fake_lib):
            with mock.patch("gwriter.session.JtagEngine", FailingJtag):
                session = WriterSession()
                with self.assertRaises(ProtocolError):
                    session.open()
        fake_handle.close.assert_called_once_with()
        self.assertIsNone(session.handle)
        self.assertTrue(session._closed)

    def _verify_session(self, data, prepared):
        session = WriterSession.__new__(WriterSession)
        session.flash_selection = object()
        session.flash = DummyFlash(data)
        session.capacity = len(data)
        return session

    def test_verify_crc_blocks_init_only_first(self):
        data = bytes((i * 7) & 0xFF for i in range(40000))
        prep = prepare_image(data, 65536)
        session = self._verify_session(data, prep)
        result = session.verify_image(prep, readback=False)
        self.assertEqual(result["verify_mode"], "crc32")
        self.assertEqual(result["blocks"], 3)
        self.assertEqual(session.flash.init_calls, [True, False, False])

    def test_verify_crc_mismatch_raises_exit_four_error(self):
        data = bytearray(b"\x00" * 2048)
        prep = prepare_image(bytes(data), 4096)
        session = self._verify_session(data, prep)
        session.flash.data[5] ^= 0xFF
        with self.assertRaises(VerificationError):
            session.verify_image(prep, readback=False)
        self.assertEqual(len(session.flash.init_calls), 3)

    def test_verify_readback_exact_compare(self):
        data = bytes(range(256))
        prep = prepare_image(data, 4096)
        session = self._verify_session(data, prep)
        result = session.verify_image(prep, readback=True)
        self.assertEqual(result["verify_mode"], "readback")
        bad = bytearray(data)
        bad[10] ^= 1
        session = self._verify_session(bad, prep)
        with self.assertRaises(VerificationError):
            session.verify_image(prep, readback=True)


if __name__ == "__main__":
    unittest.main()
