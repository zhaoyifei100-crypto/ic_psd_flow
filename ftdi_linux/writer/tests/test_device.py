import ctypes
import unittest

from gwriter.d2xx import (
    DeviceInfo,
    _DeviceListNode,
    FT_DEVICE_2232H,
    FT_DEVICE_4232H,
    FT_DEVICE_X_SERIES,
)
from gwriter.device import select_device, validate_open_candidate
from gwriter.errors import DeviceBusyError, DeviceNotFoundError, UsageError


def dev(index, serial, typ=FT_DEVICE_4232H, flags=0, loc_id=0x123):
    return DeviceInfo(
        index=index,
        flags=flags,
        type=typ,
        device_id=0x04036011,
        loc_id=loc_id,
        serial=serial,
        description="FT4232H",
    )


class DeviceTests(unittest.TestCase):
    def test_struct_size_matches_linux_x86_64_abi(self):
        self.assertEqual(ctypes.sizeof(_DeviceListNode), 104)

    def test_same_serial_duplicates_are_channel_order(self):
        devs = [dev(i, "AD8B2NFN") for i in range(4)]
        self.assertIs(select_device(devs, serial="AD8B2NFN", channel="a"), devs[0])
        self.assertIs(select_device(devs, serial="AD8B2NFN", channel="b"), devs[1])

    def test_port_suffix_serials_group_under_base_serial(self):
        devs = [dev(0, "ABC123A"), dev(1, "ABC123B")]
        self.assertEqual(select_device(devs, serial="ABC123", channel="a").index, 0)
        self.assertEqual(select_device(devs, serial="ABC123", channel="b").index, 1)
        self.assertEqual(select_device(devs, serial="ABC123B", channel="b").index, 1)

    def test_suffix_serials_override_distinct_interface_loc_ids(self):
        # Actual gse D2XX shape for FT4232H serial AD8B2NFN.
        devs = [
            dev(0, "AD8B2NFNA", loc_id=0x1071),
            dev(1, "AD8B2NFNB", loc_id=0x1072),
        ]
        self.assertEqual(select_device(devs, serial="AD8B2NFN", channel="a").serial, "AD8B2NFNA")
        self.assertEqual(select_device(devs, serial="AD8B2NFN", channel="b").serial, "AD8B2NFNB")

    def test_explicit_index_overrides_channel(self):
        devs = [dev(0, "ONE"), dev(1, "TWO")]
        self.assertEqual(select_device(devs, index=1).index, 1)

    def test_multiple_groups_need_serial(self):
        devs = [dev(0, "ONE"), dev(1, "TWO")]
        with self.assertRaises(UsageError):
            select_device(devs)

    def test_missing_channel_raises(self):
        with self.assertRaises(DeviceNotFoundError):
            select_device([dev(0, "ONE")], channel="b")

    def test_open_flag_wins_over_unpopulated_unknown_type(self):
        # Exactly what libftd2xx reports on gse while ftdi_sio owns
        # 0403:6010: Flags=1, Type=3 (UNKNOWN), empty serial.
        busy = DeviceInfo(0, 1, 3, 0, 0, "", "")
        with self.assertRaises(DeviceBusyError) as cm:
            validate_open_candidate(busy)
        self.assertIn("ftdi_sio", str(cm.exception))

    def test_2232h_is_accepted_as_mpsse(self):
        d = dev(0, "DIGILENT", FT_DEVICE_2232H)
        self.assertIs(validate_open_candidate(d), d)

    def test_ft_x_series_is_not_mpsse(self):
        d = dev(0, "FTX", FT_DEVICE_X_SERIES)
        with self.assertRaises(UsageError):
            validate_open_candidate(d)

    def test_same_serial_different_locations_is_ambiguous(self):
        devs = [dev(0, "DUP", loc_id=1), dev(1, "DUP", loc_id=2)]
        with self.assertRaises(UsageError):
            select_device(devs, serial="DUP", channel="a")


if __name__ == "__main__":
    unittest.main()
