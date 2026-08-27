"""Small ctypes wrapper for libftdi_bridge.so."""

import ctypes
import os


class FtdiBridgeError(RuntimeError):
    pass


class FtdiBridge:
    def __init__(self, index=0, library=None):
        library = library or os.environ.get("FTDI_BRIDGE_LIBRARY", "libftdi_bridge.so")
        self._lib = ctypes.CDLL(library)
        self._handle = ctypes.c_void_p()
        self._declare_api()
        self._check(
            self._lib.ftdi_bridge_open_index(index, ctypes.byref(self._handle)),
            "ftdi_bridge_open_index",
        )

    def _declare_api(self):
        lib = self._lib
        handle = ctypes.c_void_p
        byte_p = ctypes.POINTER(ctypes.c_uint8)

        lib.ftdi_bridge_open_index.argtypes = [
            ctypes.c_uint32, ctypes.POINTER(handle)
        ]
        lib.ftdi_bridge_open_index.restype = ctypes.c_int
        lib.ftdi_bridge_close.argtypes = [handle]
        lib.ftdi_bridge_close.restype = ctypes.c_int
        lib.ftdi_bridge_error_string.argtypes = [ctypes.c_int]
        lib.ftdi_bridge_error_string.restype = ctypes.c_char_p
        lib.ftdi_bridge_config_spi.argtypes = [
            handle, ctypes.c_uint32, ctypes.c_uint8, ctypes.c_uint8, ctypes.c_int
        ]
        lib.ftdi_bridge_config_spi.restype = ctypes.c_int
        lib.ftdi_bridge_config_i2c.argtypes = [handle, ctypes.c_uint32]
        lib.ftdi_bridge_config_i2c.restype = ctypes.c_int
        lib.ftdi_spi_write.argtypes = [handle, byte_p, ctypes.c_uint32]
        lib.ftdi_spi_write.restype = ctypes.c_int
        lib.ftdi_spi_transfer4.argtypes = [
            handle, byte_p, byte_p, ctypes.c_uint32
        ]
        lib.ftdi_spi_transfer4.restype = ctypes.c_int
        lib.ftdi_spi3_write_read.argtypes = [
            handle, byte_p, ctypes.c_uint32, byte_p, ctypes.c_uint32
        ]
        lib.ftdi_spi3_write_read.restype = ctypes.c_int
        lib.ftdi_i2c_write.argtypes = [
            handle, ctypes.c_uint8, byte_p, ctypes.c_uint32
        ]
        lib.ftdi_i2c_write.restype = ctypes.c_int
        lib.ftdi_i2c_write_read.argtypes = [
            handle, ctypes.c_uint8, byte_p, ctypes.c_uint32,
            byte_p, ctypes.c_uint32
        ]
        lib.ftdi_i2c_write_read.restype = ctypes.c_int

    def _check(self, status, operation):
        if status:
            message = self._lib.ftdi_bridge_error_string(status).decode()
            raise FtdiBridgeError(f"{operation}: {status} ({message})")

    @staticmethod
    def _tx_buffer(data):
        data = bytes(data)
        return data, (ctypes.c_uint8 * len(data)).from_buffer_copy(data)

    def configure_spi(self, clock_hz=1_000_000, mode=0, chip_select=3,
                      active_low=True):
        self._check(
            self._lib.ftdi_bridge_config_spi(
                self._handle, clock_hz, mode, chip_select, int(active_low)
            ),
            "ftdi_bridge_config_spi",
        )

    def configure_i2c(self, clock_hz=100_000):
        self._check(
            self._lib.ftdi_bridge_config_i2c(self._handle, clock_hz),
            "ftdi_bridge_config_i2c",
        )

    def spi_write(self, data):
        data, tx = self._tx_buffer(data)
        self._check(
            self._lib.ftdi_spi_write(self._handle, tx, len(data)),
            "ftdi_spi_write",
        )

    def spi_transfer4(self, data):
        data, tx = self._tx_buffer(data)
        rx = (ctypes.c_uint8 * len(data))()
        self._check(
            self._lib.ftdi_spi_transfer4(self._handle, tx, rx, len(data)),
            "ftdi_spi_transfer4",
        )
        return bytes(rx)

    def spi3_write_read(self, command, read_length):
        command, tx = self._tx_buffer(command)
        rx = (ctypes.c_uint8 * read_length)()
        self._check(
            self._lib.ftdi_spi3_write_read(
                self._handle, tx, len(command), rx, read_length
            ),
            "ftdi_spi3_write_read",
        )
        return bytes(rx)

    def i2c_write(self, slave_address, data):
        data, tx = self._tx_buffer(data)
        self._check(
            self._lib.ftdi_i2c_write(
                self._handle, slave_address, tx, len(data)
            ),
            "ftdi_i2c_write",
        )

    def i2c_write_read(self, slave_address, write_data, read_length):
        write_data, tx = self._tx_buffer(write_data)
        rx = (ctypes.c_uint8 * read_length)()
        self._check(
            self._lib.ftdi_i2c_write_read(
                self._handle, slave_address, tx, len(write_data), rx, read_length
            ),
            "ftdi_i2c_write_read",
        )
        return bytes(rx)

    def close(self):
        if self._handle:
            handle, self._handle = self._handle, ctypes.c_void_p()
            self._check(self._lib.ftdi_bridge_close(handle), "ftdi_bridge_close")

    def __enter__(self):
        return self

    def __exit__(self, exc_type, exc_value, traceback):
        self.close()

