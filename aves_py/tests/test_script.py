from pathlib import Path


from aves.script import parse, run
from aves.device import Mock


def test_scripts(tmp_path):
    path = tmp_path / "preview.txt"
    path.write_text("##A##\n:B:\nB0 0902 13; setup\nDelay 5\nEnd")
    assert parse(path, preview=True) == [(88, bytes.fromhex("090213")), 5]


def test_include(tmp_path):
    path = tmp_path / "test.txt"
    path.write_text('##A##\n:B:\nB0 0902 13\nEnd\n:C:\ninclude this "A" "B"\nEnd')
    bus = Mock()
    run(parse(path, "C"), bus)
    assert bus.memory[88, 0x902] == 19
