"""Regression checks for direct field editing."""
from pathlib import Path

import pytest

pytest.importorskip("PySide6")
from PySide6.QtWidgets import QApplication

from aves.gui import Workspace, parse_value


def test_numeric_input():
    assert parse_value("010") == 10
    assert parse_value("0X10") == 16
    with pytest.raises(ValueError):
        parse_value("FF")


def test_edit(tmp_path: Path):
    app = QApplication.instance() or QApplication([])
    path = tmp_path / "map.xml"
    path.write_text("""<file><device><name>Test</name><interface><name>A</name>
    <address>0xB0</address><wordsize>8</wordsize><raddr_wordsize>16</raddr_wordsize>
    <field><name>Flag</name><size>1</size><mask>{0:0x80}</mask><shift>{0:7}</shift></field>
    <field><name>Data</name><size>7</size><mask>{0:0x7f}</mask><shift>{0:0}</shift></field>
    </interface></device></file>""")
    window = Workspace()
    window.load_device(path)
    window.show()
    flag = window.model.index(1, 12)
    data = window.model.index(2, 12)
    window.probe.click()
    assert window.probe.isChecked() and window.timer.isActive()
    window.probe.click()
    assert not window.probe.isChecked() and not window.timer.isActive()
    window.probe.click()
    window.table.setCurrentIndex(flag)
    assert not window.probe.isChecked() and not window.timer.isActive()
    for expected in (128, 0, 128):
        window.edit_field(flag)
        assert window.bus.memory[88, 0] == expected
    for text, expected in (("10", 138), ("0x10", 144)):
        window.edit_field(data)
        window.editor.setText(text)
        window.editor.returnPressed.emit()
        app.processEvents()
        assert window.bus.memory[88, 0] == expected
    window.close()
