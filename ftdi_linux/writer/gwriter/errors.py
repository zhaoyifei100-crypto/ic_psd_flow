"""Error types and process exit codes for the gwriter CLI."""

from __future__ import annotations


EXIT_OK = 0
EXIT_USAGE = 1
EXIT_HARDWARE = 2
EXIT_PROGRAM = 3
EXIT_VERIFY = 4


class GWriterError(Exception):
    """Base class for expected, user-facing errors."""

    exit_code = EXIT_USAGE


class UsageError(GWriterError):
    exit_code = EXIT_USAGE


class HardwareError(GWriterError):
    exit_code = EXIT_HARDWARE


class DeviceNotFoundError(HardwareError):
    pass


class DeviceBusyError(HardwareError):
    pass


class D2XXError(HardwareError):
    def __init__(self, operation, status, detail=""):
        self.operation = operation
        self.status = int(status)
        message = "{} failed: FT status {} ({})".format(
            operation, self.status, d2xx_status_name(self.status)
        )
        if detail:
            message += ": " + detail
        super().__init__(message)


class ProtocolError(HardwareError):
    """The FTDI / JTAG / DMI / SPI target did not answer as expected."""


class ProgrammingError(GWriterError):
    exit_code = EXIT_PROGRAM


class VerificationError(GWriterError):
    exit_code = EXIT_VERIFY


_FT_STATUS_NAMES = {
    0: "FT_OK",
    1: "FT_INVALID_HANDLE",
    2: "FT_DEVICE_NOT_FOUND",
    3: "FT_DEVICE_NOT_OPENED",
    4: "FT_IO_ERROR",
    5: "FT_INSUFFICIENT_RESOURCES",
    6: "FT_INVALID_PARAMETER",
    7: "FT_INVALID_BAUD_RATE",
    8: "FT_DEVICE_NOT_OPENED_FOR_ERASE",
    9: "FT_DEVICE_NOT_OPENED_FOR_WRITE",
    10: "FT_FAILED_TO_WRITE_DEVICE",
    11: "FT_EEPROM_READ_FAILED",
    12: "FT_EEPROM_WRITE_FAILED",
    13: "FT_EEPROM_ERASE_FAILED",
    14: "FT_EEPROM_NOT_PRESENT",
    15: "FT_EEPROM_NOT_PROGRAMMED",
    16: "FT_INVALID_ARGS",
    17: "FT_NOT_SUPPORTED",
    18: "FT_OTHER_ERROR",
    19: "FT_DEVICE_LIST_NOT_READY",
}


def d2xx_status_name(status):
    return _FT_STATUS_NAMES.get(int(status), "FT_UNKNOWN_STATUS")
