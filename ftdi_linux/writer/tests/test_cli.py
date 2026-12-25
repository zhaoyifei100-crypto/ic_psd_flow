import contextlib
import io
import unittest
from unittest import mock

from gwriter import cli
from gwriter.errors import HardwareError, ProgrammingError, VerificationError


class CliTests(unittest.TestCase):
    def test_global_options_work_before_and_after_subcommand(self):
        parser = cli.build_parser()
        a = parser.parse_args(["probe", "--serial", "SN1", "--json", "--clock", "0x1000"])
        self.assertEqual(a.serial, "SN1")
        self.assertTrue(a.json)
        self.assertEqual(a.clock, 0x1000)
        b = parser.parse_args(["--slow", "--verbose", "probe", "--serial", "SN2"])
        self.assertTrue(b.slow)
        self.assertTrue(b.verbose)
        self.assertEqual(b.serial, "SN2")
        self.assertEqual(b.clock, 1_000_000)

    def test_range_parser(self):
        self.assertEqual(cli._parse_range("0x0-0x10000"), (0, 0x10000))
        with self.assertRaises(Exception):
            cli._parse_range("123")

    def test_jtag_swap_modes_and_aliases(self):
        parser = cli.build_parser()
        self.assertEqual(parser.parse_args(["probe"]).jtag_swap, "auto")
        self.assertEqual(parser.parse_args(["probe", "--jtag-swap", "on"]).jtag_swap, "on")
        self.assertEqual(parser.parse_args(["probe", "--jtag-swap", "swapped"]).jtag_swap, "on")
        self.assertEqual(parser.parse_args(["probe", "--jtag-swap", "normal"]).jtag_swap, "off")
        with contextlib.redirect_stderr(io.StringIO()):
            with self.assertRaises(SystemExit) as cm:
                parser.parse_args(["probe", "--jtag-swap", "bogus"])
        self.assertEqual(cm.exception.code, 1)

    def test_bad_cli_uses_exit_code_one(self):
        with contextlib.redirect_stderr(io.StringIO()):
            with self.assertRaises(SystemExit) as cm:
                cli.build_parser().parse_args(["probe", "--not-an-option"])
        self.assertEqual(cm.exception.code, 1)

    def test_no_command_returns_usage(self):
        with contextlib.redirect_stderr(io.StringIO()):
            rc = cli.main([])
        self.assertEqual(rc, 1)

    def test_hardware_error_maps_to_exit_two(self):
        with mock.patch.object(cli, "_execute_once", side_effect=HardwareError("nope")):
            with contextlib.redirect_stderr(io.StringIO()):
                rc = cli.main(["probe"])
        self.assertEqual(rc, 2)

    def test_verify_error_maps_to_exit_four_and_retry(self):
        calls = {"n": 0}

        def side_effect(args):
            calls["n"] += 1
            if calls["n"] == 1:
                raise VerificationError("crc mismatch")
            return 0

        with mock.patch.object(cli, "_execute_once", side_effect=side_effect):
            with contextlib.redirect_stderr(io.StringIO()):
                rc = cli.main(["verify", "--file", "x", "--retry", "1"])
        self.assertEqual(rc, 0)
        self.assertEqual(calls["n"], 2)

    def test_programming_error_maps_to_exit_three(self):
        with mock.patch.object(cli, "_execute_once", side_effect=ProgrammingError("bad")):
            with contextlib.redirect_stderr(io.StringIO()):
                rc = cli.main(["probe"])
        self.assertEqual(rc, 3)

    def test_repeat_runs_all_iterations(self):
        with mock.patch.object(cli, "_execute_once", return_value=0) as once:
            with contextlib.redirect_stderr(io.StringIO()):
                rc = cli.main(["probe", "--repeat", "3"])
        self.assertEqual(rc, 0)
        self.assertEqual(once.call_count, 3)

    def test_destructive_non_tty_without_yes_never_opens_session(self):
        with mock.patch("sys.stdin.isatty", return_value=False):
            with mock.patch.object(cli, "_make_session") as make:
                with contextlib.redirect_stderr(io.StringIO()):
                    rc = cli.main(["erase"])
        self.assertEqual(rc, 1)
        make.assert_not_called()

    def test_list_without_subcommand_dispatches_list(self):
        with mock.patch.object(cli, "_do_list", return_value=0) as listing:
            rc = cli.main(["--list"])
        self.assertEqual(rc, 0)
        listing.assert_called_once()

    def test_dry_run_needs_no_yes(self):
        args = cli.build_parser().parse_args(["erase", "--dry-run"])
        with mock.patch("sys.stdin.isatty", return_value=False):
            cli._confirm(args, "erase")

    def test_confirm_refuses_non_tty_without_yes(self):
        args = cli.build_parser().parse_args(["erase"])
        with mock.patch("sys.stdin.isatty", return_value=False):
            with self.assertRaises(Exception) as cm:
                cli._confirm(args, "erase")
        self.assertEqual(getattr(cm.exception, "exit_code", None), 1)


if __name__ == "__main__":
    unittest.main()
