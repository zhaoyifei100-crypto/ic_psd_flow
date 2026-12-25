from pathlib import Path
from zipfile import ZipFile

import pytest

from aves.script import parse, run
from aves.device import Mock


def test_scripts(tmp_path):
    archive = Path(__file__).parents[1] / "avesblue-mac-handoff.zip"
    if not archive.exists():
        pytest.skip("handoff archive unavailable")
    with ZipFile(archive) as z:
        scripts = [n for n in z.namelist() if "/samples/scripts/" in n and n.endswith(".txt")]
        assert len(scripts) == 5
        for name in scripts:
            ops = parse(Path(z.extract(name, tmp_path)), preview=True)
            assert ops
            if "2024_mpw" in name:
                assert ops[0] == (88, bytes.fromhex("090213"))


def test_include(tmp_path):
    path = tmp_path / "test.txt"
    path.write_text('##A##\n:B:\nB0 0902 13\nEnd\n:C:\ninclude this "A" "B"\nEnd')
    bus = Mock()
    run(parse(path, "C"), bus)
    assert bus.memory[88, 0x902] == 19
