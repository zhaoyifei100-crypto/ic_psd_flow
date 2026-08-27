#!/usr/bin/env python3
"""Enumerate FTDI interfaces through D2XX and LibMPSSE on Linux.

This intentionally mirrors hw_bridge/drivers/ftdi_driver.py while applying
the minimum ABI changes required on Linux x86_64.
"""

import ctypes
from pathlib import Path


FT_OK = 0
ROOT = Path(__file__).resolve().parents[2]
MPSSE_PATH = ROOT / "build" / "linux_x86_64" / "libMPSSE.so"


class FtDeviceListInfoNode(ctypes.Structure):
    _fields_ = [
        ("Flags", ctypes.c_uint32),
        ("Type", ctypes.c_uint32),
        ("ID", ctypes.c_uint32),
        ("LocId", ctypes.c_uint32),
        ("SerialNumber", ctypes.c_char * 16),
        ("Description", ctypes.c_char * 64),
        ("ftHandle", ctypes.c_void_p),
    ]


def decode(value: bytes) -> str:
    return value.split(b"\0", 1)[0].decode("ascii", errors="replace")


def enumerate_d2xx() -> int:
    d2xx = ctypes.CDLL("libftd2xx.so")
    d2xx.FT_CreateDeviceInfoList.argtypes = [ctypes.POINTER(ctypes.c_uint32)]
    d2xx.FT_CreateDeviceInfoList.restype = ctypes.c_uint32
    d2xx.FT_GetDeviceInfoList.argtypes = [
        ctypes.POINTER(FtDeviceListInfoNode),
        ctypes.POINTER(ctypes.c_uint32),
    ]
    d2xx.FT_GetDeviceInfoList.restype = ctypes.c_uint32

    count = ctypes.c_uint32()
    status = d2xx.FT_CreateDeviceInfoList(ctypes.byref(count))
    print(f"D2XX FT_CreateDeviceInfoList: status={status}, count={count.value}")
    if status != FT_OK or not count.value:
        return count.value

    nodes = (FtDeviceListInfoNode * count.value)()
    status = d2xx.FT_GetDeviceInfoList(nodes, ctypes.byref(count))
    print(f"D2XX FT_GetDeviceInfoList: status={status}, count={count.value}")
    for index, node in enumerate(nodes[:count.value]):
        print(
            f"  [{index}] type={node.Type} id=0x{node.ID:08x} "
            f"loc=0x{node.LocId:08x} flags=0x{node.Flags:08x} "
            f"serial={decode(node.SerialNumber)!r} "
            f"description={decode(node.Description)!r}"
        )
    return count.value


def enumerate_mpsse() -> int:
    mpsse = ctypes.CDLL(str(MPSSE_PATH))
    mpsse.Init_libMPSSE.argtypes = []
    mpsse.Init_libMPSSE.restype = None
    mpsse.Cleanup_libMPSSE.argtypes = []
    mpsse.Cleanup_libMPSSE.restype = None
    mpsse.I2C_GetNumChannels.argtypes = [ctypes.POINTER(ctypes.c_uint32)]
    mpsse.I2C_GetNumChannels.restype = ctypes.c_uint32

    count = ctypes.c_uint32()
    mpsse.Init_libMPSSE()
    try:
        status = mpsse.I2C_GetNumChannels(ctypes.byref(count))
        print(f"LibMPSSE I2C_GetNumChannels: status={status}, count={count.value}")
    finally:
        mpsse.Cleanup_libMPSSE()
    return count.value


if __name__ == "__main__":
    enumerate_d2xx()
    enumerate_mpsse()
