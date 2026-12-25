from pathlib import Path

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
    path = tmp_path / "map.xml"
    path.write_text("""<file><device><name>Test</name><interface><name>CDR</name>
    <address>0xB0</address><wordsize>8</wordsize><raddr_wordsize>16</raddr_wordsize>
    <field><name>eth_bgr_pd</name><size>1</size><address>0x0900.4</address>
    <mask>{0x0900:0x10}</mask><shift>{0x0900:4}</shift>
    <indexval index="0">On</indexval><indexval index="1">Off</indexval></field>
    <field><name>wide</name><size>11</size><mask>{0x904:7,0x905:255}</mask>
    <shift>{0x904:-8,0x905:0}</shift></field></interface></device></file>""")
    return Device(path)


def test_map(device):
    assert len(device.interfaces) == 1
    assert len(device.fields) == 2
    assert sum(len(f.labels) for f in device.fields) == 2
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
