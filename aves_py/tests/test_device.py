from pathlib import Path
from zipfile import ZipFile

import pytest

from aves.device import Device, Mock
from aves.cli import FtdiBus
from unittest.mock import Mock as Stub


def test_ftdi(device):
    controller = Stub()
    controller.exchange.return_value = b"\xa5"
    device.resolve("eth_bgr_pd", "CDR").write(FtdiBus(controller), 1)
    controller.exchange.assert_called_once_with(88, b"\x09\x00", 1)
    controller.write.assert_called_once_with(88, b"\x09\x00\xb5")


@pytest.fixture
def device(tmp_path):
    archive = Path(__file__).parents[1] / "avesblue-mac-handoff.zip"
    if not archive.exists():
        pytest.skip("handoff archive unavailable")
    with ZipFile(archive) as z:
        return Device(z.extract("avesblue-mac-handoff/samples/device/GSE1K2_NTO.xml", tmp_path))


def test_map(device):
    assert len(device.interfaces) == 11
    assert len(device.fields) == 829
    assert sum(len(f.labels) for f in device.fields) == 212
    field = device.resolve("eth_bgr_pd", "CDR")
    bus = Mock()
    bus.memory[88, 0x900] = 0xA5
    field.write(bus, 1)
    assert bus.trace == [(88, b"\x09\x00", 1), (88, b"\x09\x00\xb5", 0)]
    assert field.read(bus) == 1
    with pytest.raises(ValueError):
        field.write(bus, 2)


def test_multi(device):
    field = next(f for f in device.fields if f.masks == {0x904: 7, 0x905: 255})
    bus = Mock()
    bus.memory[88, 0x904] = 0xF8
    field.write(bus, 0x345)
    assert field.read(bus) == 0x345
    assert bus.memory[88, 0x904] == 0xFB
