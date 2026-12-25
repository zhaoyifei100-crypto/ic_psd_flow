from pathlib import Path

import pytest

from aves.device import Device, Mock
from aves.script import parse, run

DATA = Path(__file__).parent


def test_gsv6221():
    xml = DATA / "GSV6221_R1.xml"
    script = DATA / "gsv6221_scripts.txt"
    if not xml.exists() or not script.exists():
        pytest.skip("GSV6221 local fixtures unavailable")
    device = Device(xml)
    assert (len(device.interfaces), len(device.fields)) == (131, 30524)
    bus = Mock()
    run(parse(script, "01-01 Chip Power Up"), bus)
    assert len(bus.trace) == 93
    assert bus.trace[0] == (0x58, bytes.fromhex("074b40"), 0)
    field = device.resolve("RX1_PWR_DN", "TopPrim")
    field.write(bus, 1)
    assert field.read(bus) == 1
    assert len(parse(script, preview=True)) == 25064
    with pytest.raises(ValueError, match="00A244"):
        parse(script)
