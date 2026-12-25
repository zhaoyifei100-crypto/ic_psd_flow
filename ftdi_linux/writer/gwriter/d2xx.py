"""Minimal, dependency-free ctypes binding to the FTDI D2XX shared library.

Only the small subset of the D2XX ABI needed by gwriter is declared.  The
binding uses the Linux x86-64 libftd2xx ABI (0-based index handles, 32-bit
status/DWORD values, 8-byte FT_HANDLE pointers).
"""

from __future__ import annotations

import ctypes
import os
import time
from dataclasses import dataclass

from .errors import D2XXError, DeviceBusyError, DeviceNotFoundError, HardwareError


FT_OK = 0
FT_OPEN_BY_SERIAL_NUMBER = 1
FT_OPEN_BY_DESCRIPTION = 2
FT_OPEN_BY_LOCATION = 4

FT_PURGE_RX = 1
FT_PURGE_TX = 2
FT_BITMODE_RESET = 0
FT_BITMODE_MPSSE = 2

FT_DEVICE_2232C = 4
FT_DEVICE_232R = 5
FT_DEVICE_2232H = 6
FT_DEVICE_4232H = 7
FT_DEVICE_232H = 8
FT_DEVICE_X_SERIES = 9

FT_DEVICE_NAMES = {
    0: "BM",
    1: "AM",
    2: "100AX",
    3: "UNKNOWN",
    4: "FT2232C/D",
    5: "FT232R",
    6: "FT2232H",
    7: "FT4232H",
    8: "FT232H",
    9: "FT-X",
}


class _DeviceListNode(ctypes.Structure):
    _fields_ = [
        ("Flags", ctypes.c_uint32),
        ("Type", ctypes.c_uint32),
        ("ID", ctypes.c_uint32),
        ("LocId", ctypes.c_uint32),
        ("SerialNumber", ctypes.c_char * 16),
        ("Description", ctypes.c_char * 64),
        ("ftHandle", ctypes.c_void_p),
    ]


@dataclass(frozen=True)
class DeviceInfo:
    index: int
    flags: int
    type: int
    device_id: int
    loc_id: int
    serial: str
    description: str

    @property
    def is_open(self):
        return bool(self.flags & 1)

    @property
    def type_name(self):
        return FT_DEVICE_NAMES.get(self.type, "TYPE_{}".format(self.type))

    @property
    def mpsse_capable(self):
        # The original Windows tool explicitly supported FT2232 and FT4232H.
        # The H/X families expose the same MPSSE command set and are useful for
        # the lab FT2232H (Digilent) as well.
        return self.type in (
            FT_DEVICE_2232C,
            FT_DEVICE_2232H,
            FT_DEVICE_4232H,
            FT_DEVICE_232H,
        )

    def as_dict(self):
        return {
            "index": self.index,
            "flags": self.flags,
            "type": self.type,
            "type_name": self.type_name,
            "id": "0x{:08x}".format(self.device_id),
            "loc_id": "0x{:08x}".format(self.loc_id),
            "serial": self.serial,
            "description": self.description,
            "open": self.is_open,
        }


def _decode_c_string(value):
    value = value.split(b"\0", 1)[0]
    return value.decode("utf-8", "replace").strip()


class D2XXLibrary:
    """Wrapper around the process-wide libftd2xx functions."""

    def __init__(self, library=None):
        if library is None:
            library = os.environ.get("GWITER_D2XX_LIBRARY", "libftd2xx.so")
        try:
            self.lib = ctypes.CDLL(library)
        except OSError as exc:
            raise HardwareError(
                "cannot load FTDI D2XX library {!r}: {} "
                "(set GWITER_D2XX_LIBRARY to libftd2xx.so)".format(library, exc)
            )
        self._declare()

    def _fn(self, name, argtypes, restype=ctypes.c_uint32):
        try:
            fn = getattr(self.lib, name)
        except AttributeError as exc:
            raise HardwareError(
                "FTDI D2XX library is missing required symbol {}".format(name)
            ) from exc
        fn.argtypes = argtypes
        fn.restype = restype
        return fn

    def _declare(self):
        self.FT_CreateDeviceInfoList = self._fn(
            "FT_CreateDeviceInfoList", [ctypes.POINTER(ctypes.c_uint32)]
        )
        self.FT_GetDeviceInfoList = self._fn(
            "FT_GetDeviceInfoList",
            [ctypes.POINTER(_DeviceListNode), ctypes.POINTER(ctypes.c_uint32)],
        )
        self.FT_ListDevices = self._fn(
            "FT_ListDevices",
            [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_uint32],
        )
        self.FT_Open = self._fn(
            "FT_Open", [ctypes.c_int, ctypes.POINTER(ctypes.c_void_p)]
        )
        self.FT_OpenEx = self._fn(
            "FT_OpenEx",
            [ctypes.c_void_p, ctypes.c_uint32, ctypes.POINTER(ctypes.c_void_p)],
        )
        self.FT_Close = self._fn("FT_Close", [ctypes.c_void_p])
        self.FT_ResetDevice = self._fn("FT_ResetDevice", [ctypes.c_void_p])
        self.FT_Purge = self._fn(
            "FT_Purge", [ctypes.c_void_p, ctypes.c_uint32]
        )
        self.FT_SetChars = self._fn(
            "FT_SetChars",
            [
                ctypes.c_void_p,
                ctypes.c_uint8,
                ctypes.c_uint8,
                ctypes.c_uint8,
                ctypes.c_uint8,
            ],
        )
        self.FT_SetTimeouts = self._fn(
            "FT_SetTimeouts",
            [ctypes.c_void_p, ctypes.c_uint32, ctypes.c_uint32],
        )
        self.FT_SetLatencyTimer = self._fn(
            "FT_SetLatencyTimer", [ctypes.c_void_p, ctypes.c_uint8]
        )
        self.FT_SetBitMode = self._fn(
            "FT_SetBitMode",
            [ctypes.c_void_p, ctypes.c_uint8, ctypes.c_uint8],
        )
        self.FT_SetUSBParameters = self._fn(
            "FT_SetUSBParameters",
            [ctypes.c_void_p, ctypes.c_uint32, ctypes.c_uint32],
        )
        self.FT_GetQueueStatus = self._fn(
            "FT_GetQueueStatus",
            [ctypes.c_void_p, ctypes.POINTER(ctypes.c_uint32)],
        )
        self.FT_Write = self._fn(
            "FT_Write",
            [
                ctypes.c_void_p,
                ctypes.c_void_p,
                ctypes.c_uint32,
                ctypes.POINTER(ctypes.c_uint32),
            ],
        )
        self.FT_Read = self._fn(
            "FT_Read",
            [
                ctypes.c_void_p,
                ctypes.c_void_p,
                ctypes.c_uint32,
                ctypes.POINTER(ctypes.c_uint32),
            ],
        )
        self.FT_GetDeviceInfo = self._fn(
            "FT_GetDeviceInfo",
            [
                ctypes.c_void_p,
                ctypes.POINTER(ctypes.c_uint32),
                ctypes.POINTER(ctypes.c_uint32),
                ctypes.c_char_p,
                ctypes.c_char_p,
                ctypes.c_void_p,
            ],
        )
        self.FT_CyclePort = self._fn("FT_CyclePort", [ctypes.c_void_p])
        self.FT_GetLibraryVersion = self._fn(
            "FT_GetLibraryVersion", [ctypes.POINTER(ctypes.c_uint32)]
        )
        self.FT_SetVIDPID = self._fn(
            "FT_SetVIDPID", [ctypes.c_uint32, ctypes.c_uint32]
        )

    def check(self, status, operation):
        if int(status) != FT_OK:
            raise D2XXError(operation, status)

    def library_version(self):
        value = ctypes.c_uint32()
        self.check(self.FT_GetLibraryVersion(ctypes.byref(value)), "FT_GetLibraryVersion")
        return int(value.value)

    def list_devices(self):
        count = ctypes.c_uint32()
        status = self.FT_CreateDeviceInfoList(ctypes.byref(count))
        # On some libftd2xx builds the very first call can return BUSY; retry
        # briefly; normal errors are raised.
        if status == 19:  # FT_DEVICE_LIST_NOT_READY
            time.sleep(0.05)
            status = self.FT_CreateDeviceInfoList(ctypes.byref(count))
        self.check(status, "FT_CreateDeviceInfoList")
        if count.value == 0:
            return []
        nodes = (_DeviceListNode * int(count.value))()
        got = ctypes.c_uint32(int(count.value))
        self.check(
            self.FT_GetDeviceInfoList(nodes, ctypes.byref(got)),
            "FT_GetDeviceInfoList",
        )
        result = []
        for i in range(int(got.value)):
            node = nodes[i]
            result.append(
                DeviceInfo(
                    index=i,
                    flags=int(node.Flags),
                    type=int(node.Type),
                    device_id=int(node.ID),
                    loc_id=int(node.LocId),
                    serial=_decode_c_string(node.SerialNumber),
                    description=_decode_c_string(node.Description),
                )
            )
        return result

    def open_index(self, index):
        handle = ctypes.c_void_p()
        status = self.FT_Open(int(index), ctypes.byref(handle))
        if int(status) == 2:  # FT_DEVICE_NOT_FOUND
            raise DeviceNotFoundError(
                "FTDI device index {} not found (D2XX status 2)".format(index)
            )
        if int(status) in (1, 3):  # invalid handle / device not opened
            raise DeviceBusyError(
                "cannot open FTDI index {}: D2XX status {} ({}). "
                "Another process, or Linux ftdi_sio, may hold the interface. "
                "Unbind the MPSSE interface from ftdi_sio; see "
                "docs/LINUX_USAGE.md. The CLI never runs sudo for you.".format(
                    index, int(status), _status_text(int(status))
                )
            )
        self.check(status, "FT_Open")
        return D2XXDevice(self, handle)


def _status_text(status):
    from .errors import d2xx_status_name

    return d2xx_status_name(status)


class D2XXDevice:
    """One opened D2XX interface (one MPSSE channel on a multi-port device)."""

    def __init__(self, library, handle, info=None):
        self._lib = library
        self._handle = handle
        self.info = info
        self._closed = False

    @property
    def is_open(self):
        return not self._closed and bool(self._handle)

    def _require(self):
        if not self.is_open:
            raise HardwareError("operation on a closed FTDI device")

    def _check(self, status, operation):
        if int(status) != FT_OK:
            raise D2XXError(operation, status)

    def reset(self):
        self._require()
        self._check(self._lib.FT_ResetDevice(self._handle), "FT_ResetDevice")

    def purge(self, mask=FT_PURGE_RX | FT_PURGE_TX):
        self._require()
        self._check(self._lib.FT_Purge(self._handle, mask), "FT_Purge")

    def set_chars(self, event_char=0, event_enabled=0, error_char=0, error_enabled=0):
        self._require()
        self._check(
            self._lib.FT_SetChars(
                self._handle,
                int(event_char),
                int(event_enabled),
                int(error_char),
                int(error_enabled),
            ),
            "FT_SetChars",
        )

    def set_timeouts(self, read_ms=500, write_ms=500):
        self._require()
        self._check(
            self._lib.FT_SetTimeouts(self._handle, int(read_ms), int(write_ms)),
            "FT_SetTimeouts",
        )

    def set_latency(self, latency_ms=1):
        self._require()
        self._check(
            self._lib.FT_SetLatencyTimer(self._handle, int(latency_ms)),
            "FT_SetLatencyTimer",
        )

    def set_bitmode(self, mask, mode):
        self._require()
        self._check(
            self._lib.FT_SetBitMode(self._handle, int(mask), int(mode)),
            "FT_SetBitMode",
        )

    def set_usb_parameters(self, in_size=65535, out_size=65535):
        self._require()
        self._check(
            self._lib.FT_SetUSBParameters(self._handle, int(in_size), int(out_size)),
            "FT_SetUSBParameters",
        )

    def queue_status(self):
        self._require()
        count = ctypes.c_uint32()
        self._check(
            self._lib.FT_GetQueueStatus(self._handle, ctypes.byref(count)),
            "FT_GetQueueStatus",
        )
        return int(count.value)

    def write(self, data):
        self._require()
        data = bytes(data)
        if not data:
            return 0
        buf = (ctypes.c_uint8 * len(data)).from_buffer_copy(data)
        written = ctypes.c_uint32()
        self._check(
            self._lib.FT_Write(
                self._handle,
                ctypes.cast(buf, ctypes.c_void_p),
                len(data),
                ctypes.byref(written),
            ),
            "FT_Write",
        )
        return int(written.value)

    def write_all(self, data, chunk_size=32768):
        data = bytes(data)
        offset = 0
        while offset < len(data):
            part = data[offset : offset + int(chunk_size)]
            got = self.write(part)
            if got <= 0:
                raise HardwareError("FT_Write reported zero bytes written")
            offset += got

    def read(self, count):
        self._require()
        count = int(count)
        if count <= 0:
            return b""
        buf = (ctypes.c_uint8 * count)()
        received = ctypes.c_uint32()
        self._check(
            self._lib.FT_Read(
                self._handle,
                ctypes.cast(buf, ctypes.c_void_p),
                count,
                ctypes.byref(received),
            ),
            "FT_Read",
        )
        return bytes(buf[: int(received.value)])

    def read_exact(self, count, timeout_ms=1000, poll_ms=1):
        count = int(count)
        chunks = bytearray()
        deadline = time.monotonic() + max(0.001, float(timeout_ms) / 1000.0)
        while len(chunks) < count:
            queued = self.queue_status()
            if queued:
                want = min(max(queued, 1), count - len(chunks))
                data = self.read(want)
                if data:
                    chunks.extend(data)
                    continue
            if time.monotonic() >= deadline:
                raise HardwareError(
                    "FTDI read timeout: wanted {} bytes, got {} after {} ms".format(
                        count, len(chunks), timeout_ms
                    )
                )
            time.sleep(max(0.0005, float(poll_ms) / 1000.0))
        return bytes(chunks)

    def drain_rx(self):
        chunks = bytearray()
        while True:
            queued = self.queue_status()
            if queued <= 0:
                break
            data = self.read(queued)
            if not data:
                break
            chunks.extend(data)
        return bytes(chunks)

    def close(self):
        if not self._closed and self._handle:
            handle, self._handle = self._handle, None
            self._closed = True
            status = self._lib.FT_Close(handle)
            if int(status) != FT_OK:
                raise D2XXError("FT_Close", status)

    def __enter__(self):
        return self

    def __exit__(self, exc_type, exc, tb):
        self.close()
