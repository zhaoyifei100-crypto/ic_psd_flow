"""Native Qt workspace for AVES register maps and scripts."""
import sys
from pathlib import Path

from PySide6.QtCore import QAbstractTableModel, QModelIndex, Qt, QTimer
from PySide6.QtGui import QColor
from PySide6.QtWidgets import (
    QApplication, QCheckBox, QFileDialog, QHBoxLayout, QHeaderView, QLabel,
    QLineEdit, QMainWindow, QMessageBox, QPlainTextEdit, QPushButton, QSplitter,
    QListWidget, QTabWidget, QTableView, QTreeWidget, QTreeWidgetItem, QVBoxLayout, QWidget,
)

from .device import Device, Mock
from .script import load


class Registers(QAbstractTableModel):
    """Keep the register map in memory and render only requested cells."""

    headers = ("I²C", "Register", "Field", "7", "6", "5", "4", "3", "2", "1", "0", "Hex", "Value")
    colors = [QColor(c) for c in ("#e0edf7", "#f6f8fb", "#c7e9df")]

    def __init__(self, bus, parent):
        """Create an empty view over a shared simulated register bank."""
        super().__init__(parent)
        self.bus = bus
        self.rows = []
        self.groups = {}
        self.slave = self.width = 0

    def attach(self, interface, fields):
        """Index each register once when switching interfaces."""
        self.slave, self.width = interface
        self.groups = {}
        for field in fields:
            for reg in field.masks:
                self.groups.setdefault(reg, []).append(field)

        rows = []
        for reg, fields in sorted(self.groups.items()):
            rows.append((reg, None))
            rows.extend((reg, f) for f in fields)
        self.beginResetModel()
        self.rows = rows
        self.endResetModel()

    def rowCount(self, parent=QModelIndex()):
        """Return the number of visible rows."""
        return 0 if parent.isValid() else len(self.rows)

    def columnCount(self, parent=QModelIndex()):
        """Return the number of register columns."""
        return len(self.headers)

    def headerData(self, section, orientation, role=Qt.DisplayRole):
        """Provide bit numbers in descending order."""
        if orientation == Qt.Horizontal and role == Qt.DisplayRole:
            return self.headers[section]

    def value(self, field):
        """Decode a field from the current register snapshot."""
        value = 0
        for reg, mask in field.masks.items():
            raw = self.bus.memory.get((self.slave, reg), 0) & mask
            shift = field.shifts[reg]
            value |= raw >> shift if shift >= 0 else raw << -shift
        return value

    def data(self, index, role=Qt.DisplayRole):
        """Render register bytes, masked bits and field choices on demand."""
        if not index.isValid():
            return None
        reg, field = self.rows[index.row()]
        col = index.column()
        bit = 10 - col
        active = 0 <= bit < 8 and (not field or field.masks[reg] & (1 << bit))
        if role == Qt.BackgroundRole:
            return self.colors[0 if not field else 2 if active else 1]
        if role == Qt.TextAlignmentRole and col not in (2, 12):
            return int(Qt.AlignCenter)
        if role != Qt.DisplayRole:
            return None
        if col == 0:
            return f"{self.slave << 1:02X}"
        if col == 1:
            return f"{reg:0{self.width * 2}X}"
        if col == 2:
            return field.name if field else "Register"
        raw = self.bus.memory.get((self.slave, reg), 0)
        if active:
            return str((raw >> bit) & 1)
        if col == 11 and not field:
            return f"{raw:02X}"
        if col == 12 and field:
            value = self.value(field)
            label = f"{value}  {field.labels[value]}" if value in field.labels else str(value)
            return label
        return ""

    def changed(self, registers=None):
        """Invalidate only affected bytes and fields spanning those bytes."""
        for row, (reg, field) in enumerate(self.rows):
            if registers is None or reg in registers or field and registers.intersection(field.masks):
                self.dataChanged.emit(self.index(row, 3), self.index(row, 12))


def parse_value(text: str) -> int:
    """Parse a decimal value or an explicitly prefixed hexadecimal value."""
    text = text.strip()
    return int(text, 16 if text.lower().startswith("0x") else 10)


class Workspace(QMainWindow):
    """Browse interfaces, access fields and run selected script paragraphs."""

    def __init__(self):
        """Initialize the workspace with a persistent simulated register bank."""
        super().__init__()
        self.setWindowTitle("AVES Python")
        self.resize(1120, 740)
        self.bus = Mock()
        self.device = None
        self.model = Registers(self.bus, self)
        self.editor = None
        self.split = QSplitter()
        self.setCentralWidget(self.split)
        self.log = QPlainTextEdit()
        self.log.setReadOnly(True)
        self.log.setMaximumBlockCount(5000)
        self.timer = QTimer(self)
        self.timer.timeout.connect(self.read)
        self.build_device()
        self.tabs = QTabWidget()
        self.split.addWidget(self.tabs)
        self.build_scripts()
        self.build_search()
        self.resize(1370, 820)
        menu = self.menuBar().addMenu("File")
        menu.addAction("Device XML…", self.open_device)
        menu.addAction("Script…", self.open_script)
        self.statusBar().showMessage("Mock I²C  •  Offline")

    def button(self, layout, label, callback):
        """Append a button to a layout."""
        button = QPushButton(label)
        button.clicked.connect(callback)
        layout.addWidget(button)
        return button

    def build_device(self):
        """Build the interface browser and field editor."""
        page = QWidget()
        layout = QVBoxLayout(page)
        actions = QHBoxLayout()
        self.button(actions, "Open XML", self.open_device)
        actions.addStretch()
        self.button(actions, "Read", self.read)
        self.probe = self.button(actions, "Probe 1s", self.toggle_probe)
        self.probe.setCheckable(True)
        self.probe.setStyleSheet(
            "QPushButton:checked { background: #145c94; color: white; "
            "border: 2px inset #104570; border-radius: 5px; padding: 3px 8px; }"
        )
        layout.addLayout(actions)
        self.interfaces = QListWidget()
        self.interfaces.setAccessibleName("XML pages")
        self.interfaces.setUniformItemSizes(True)
        self.interfaces.setVerticalScrollMode(QListWidget.ScrollPerPixel)
        self.interfaces.setHorizontalScrollBarPolicy(Qt.ScrollBarAlwaysOff)
        self.interfaces.setMinimumWidth(100)
        self.interfaces.setStyleSheet("QListWidget::item { padding: 4px 6px; }")
        self.interfaces.currentRowChanged.connect(self.refresh)
        self.table = QTableView()
        self.table.setModel(self.model)
        self.table.clicked.connect(self.edit_field)
        self.table.verticalHeader().hide()
        self.table.verticalHeader().setDefaultSectionSize(29)
        self.table.horizontalHeader().setMinimumSectionSize(24)
        for index, width in enumerate([48, 80, 225, *([26] * 8), 58]):
            self.table.setColumnWidth(index, width)
        self.table.horizontalHeader().setSectionResizeMode(12, QHeaderView.Stretch)
        self.table.setEditTriggers(QTableView.NoEditTriggers)
        self.table.setSelectionBehavior(QTableView.SelectRows)
        self.table.setSelectionMode(QTableView.SingleSelection)
        self.table.selectionModel().currentChanged.connect(self.select)
        browser = QSplitter()
        browser.setChildrenCollapsible(False)
        browser.addWidget(self.interfaces)
        browser.addWidget(self.table)
        browser.setStretchFactor(0, 0)
        browser.setStretchFactor(1, 1)
        browser.setSizes([164, 790])
        layout.addWidget(browser)
        left = QSplitter(Qt.Vertical)
        left.addWidget(page)
        left.addWidget(self.log)
        left.setSizes([580, 190])
        self.split.addWidget(left)

    def open_device(self):
        """Choose a register map."""
        path, _ = QFileDialog.getOpenFileName(self, "Device XML", "", "XML (*.xml)")
        if path:
            self.load_device(Path(path))

    def load_device(self, path):
        """Load and display all interfaces."""
        try:
            device = Device(path)
        except Exception as error:
            self.error(error)
            return
        self.device = device
        self.setWindowTitle(f"AVES Python — {device.name}")
        self.by_interface = {name: [] for name in device.interfaces}
        for field in device.fields:
            self.by_interface[field.interface].append(field)
        self.interfaces.blockSignals(True)
        self.interfaces.clear()
        self.interfaces.addItems(list(device.interfaces))
        self.interfaces.setCurrentRow(0)
        self.interfaces.blockSignals(False)
        self.refresh()
        if self.include_all.isChecked():
            self.search()
        self.log.appendPlainText(f"{path.name}: {len(device.fields)} fields")

    def refresh(self):
        """Group fields by register and show every byte of split fields."""
        if not self.device or self.interfaces.currentRow() < 0:
            return
        name = self.interfaces.currentItem().text()
        self.model.attach(self.device.interfaces[name], self.by_interface[name])
        if not self.include_all.isChecked():
            self.search()

    def build_search(self):
        """Build the search pane independently of the register map."""
        page = QWidget()
        layout = QVBoxLayout(page)
        self.query = QLineEdit()
        self.query.setPlaceholderText("Field name or register address")
        self.query.setClearButtonEnabled(True)
        self.include_all = QCheckBox("Include all")
        self.count = QLabel()
        self.results = QTreeWidget()
        self.results.setHeaderLabel("Double-click to jump")
        self.results.itemDoubleClicked.connect(self.jump)
        self.results.itemExpanded.connect(self.populate)
        for widget in (self.query, self.include_all, self.count, self.results):
            layout.addWidget(widget)
        self.tabs.addTab(page, "Search")
        self.search_timer = QTimer(self)
        self.search_timer.setSingleShot(True)
        self.search_timer.timeout.connect(self.search)
        self.query.textChanged.connect(lambda: self.search_timer.start(150))
        self.include_all.toggled.connect(self.search)
        self.matches = {}

    def search(self):
        """Match names and all register bytes, creating children only on expansion."""
        self.search_timer.stop()
        self.results.clear()
        self.matches.clear()
        query = self.query.text().strip().casefold()
        if not query or not self.device:
            self.count.clear()
            return
        current = self.interfaces.currentRow()
        pages = range(self.interfaces.count()) if self.include_all.isChecked() else [current]
        total = 0
        for page in pages:
            name = self.interfaces.item(page).text()
            width = self.device.interfaces[name][1] * 2
            hits = []
            for field in self.by_interface[name]:
                by_name = query in field.name.casefold()
                for reg in field.masks:
                    address = f"0x{reg:0{width}x}"
                    if by_name or query in address:
                        hits.append((reg, field))
                        if by_name:
                            break
            if hits:
                self.matches[page] = sorted(hits, key=lambda hit: hit[0])
                group = QTreeWidgetItem(self.results, [f"{name} ({len(hits)})"])
                group.setData(0, Qt.UserRole, page)
                group.setChildIndicatorPolicy(QTreeWidgetItem.ShowIndicator)
                total += len(hits)
        unit = "page" if len(self.matches) == 1 else "pages"
        self.count.setText(f"{total} results · {len(self.matches)} {unit}")
        if self.matches:
            self.results.topLevelItem(0).setExpanded(True)

    def populate(self, group):
        """Populate one interface branch on demand."""
        if group.parent() or group.childCount():
            return
        page = group.data(0, Qt.UserRole)
        width = self.device.interfaces[self.interfaces.item(page).text()][1] * 2
        for index, (reg, field) in enumerate(self.matches[page]):
            item = QTreeWidgetItem(group, [f"0x{reg:0{width}X}  {field.name}"])
            item.setData(0, Qt.UserRole, index)

    def jump(self, item, column):
        """Select and center the exact register row, including duplicate field names."""
        if not item.parent():
            return
        page = item.parent().data(0, Qt.UserRole)
        reg, field = self.matches[page][item.data(0, Qt.UserRole)]
        self.interfaces.setCurrentRow(page)
        self.interfaces.scrollToItem(self.interfaces.currentItem())
        row = next(i for i, (address, entry) in enumerate(self.model.rows)
                   if address == reg and entry is field)
        index = self.model.index(row, 2)
        self.table.setCurrentIndex(index)
        self.table.scrollTo(index, QTableView.PositionAtCenter)

    def edit_field(self, index):
        """Toggle one bit or open a numeric editor in the Value cell."""
        field = self.model.rows[index.row()][1]
        if field is None or index.column() != 12:
            return
        if self.editor is not None:
            self.editor.deleteLater()
        value = self.model.value(field)
        if field.size == 1:
            self.write(field, 1 - value)
            return
        editor = QLineEdit(self.table.viewport())
        self.editor = editor
        editor.destroyed.connect(lambda: self.clear_editor(editor))
        editor.setAccessibleName(field.name)
        editor.setText(str(value))
        editor.setGeometry(self.table.visualRect(index))
        editor.returnPressed.connect(lambda: self.submit(field, editor))
        editor.editingFinished.connect(editor.deleteLater)
        editor.show()
        editor.setFocus()
        editor.selectAll()
        self.model.modelAboutToBeReset.connect(editor.deleteLater)
        self.table.verticalScrollBar().valueChanged.connect(editor.deleteLater)
        self.table.horizontalScrollBar().valueChanged.connect(editor.deleteLater)

    def clear_editor(self, editor):
        """Clear the reference when the active editor closes."""
        if editor is self.editor:
            self.editor = None

    def select(self):
        """Stop polling when the selected row changes."""
        self.timer.stop()
        self.probe.setChecked(False)
        self.probe.setText("Probe 1s")

    def read(self):
        """Refresh the visible register values."""
        self.model.changed()
        self.statusBar().showMessage("Mock I²C  •  Refreshed")

    def submit(self, field, editor: QLineEdit) -> None:
        """Commit the typed value on Return and discard invalid edits."""
        try:
            self.write(field, parse_value(editor.text()))
        except ValueError as error:
            self.error(error)
        editor.deleteLater()

    def write(self, field, value: int) -> None:
        """Apply a field change and repaint only related bytes."""
        self.bus.width = field.width
        field.write(self.bus, value)
        message = f"{field.interface}.{field.name} = {hex(value)}"
        self.log.appendPlainText(f"Write {message}")
        self.statusBar().showMessage(f"Mock I²C  •  {message}")
        self.model.changed(set(field.masks))

    def toggle_probe(self) -> None:
        """Keep the pressed state synchronized with the polling timer."""
        if self.probe.isChecked() and self.model.rows:
            self.timer.start(1000)
            self.probe.setText("Stop probe")
        else:
            self.select()

    def build_scripts(self):
        """Create a paragraph selector and transaction preview."""
        page = QWidget()
        layout = QVBoxLayout(page)
        controls = QHBoxLayout()
        self.button(controls, "Open script", self.open_script)
        self.button(controls, "Preview", self.preview)
        self.button(controls, "Run mock", self.execute)
        layout.addLayout(controls)
        self.sections = QTreeWidget()
        self.sections.setHeaderLabel("Scripts  •  Double-click to run")
        self.sections.itemDoubleClicked.connect(lambda item, column: self.execute())
        layout.addWidget(self.sections)
        self.tabs.addTab(page, "Scripts")
        self.split.setSizes([980, 390])
        self.runner = QTimer(self)
        self.runner.setSingleShot(True)
        self.runner.timeout.connect(self.step)
        self.pending = None

    def open_script(self):
        """Choose an AVES text script."""
        path, _ = QFileDialog.getOpenFileName(self, "Script", "", "Text (*.txt)")
        if path:
            self.load_script(Path(path))

    def load_script(self, path):
        """List available paragraphs in file order."""
        try:
            paths, self.operations = load(path)
        except (ValueError, OSError) as error:
            self.error(error)
            return
        self.sections.clear()
        parents = {}
        first = None
        for key in paths:
            parent = self.sections.invisibleRootItem()
            for depth, title in enumerate(key[:-1]):
                if title:
                    prefix = key[:depth + 1]
                    if prefix not in parents:
                        parents[prefix] = QTreeWidgetItem(parent, [title])
                    parent = parents[prefix]
            item = QTreeWidgetItem(parent, [key[-1]])
            item.setData(0, Qt.UserRole, key)
            if first is None:
                first = item
        if first:
            self.sections.setCurrentItem(first)
            self.sections.scrollToItem(first)
        self.log.appendPlainText(f"{path.name}: {len(paths)} paragraphs")

    def preview(self):
        """Show the selected operations without executing them."""
        self.process(True)

    def execute(self):
        """Run the selected paragraph in the mock register bank."""
        self.process(False)

    def process(self, preview):
        """Validate the complete selection before starting any writes."""
        item = self.sections.currentItem()
        key = item.data(0, Qt.UserRole) if item else None
        if not key or self.pending is not None:
            return
        try:
            ops = self.operations(tuple(key), preview)
        except ValueError as error:
            self.log.appendPlainText(str(error))
            return
        self.log.appendPlainText(f"{'Preview' if preview else 'Running'}: {key[-1]}")
        if preview:
            self.log.appendPlainText("\n".join(self.describe(op) for op in ops))
            return
        self.pending = iter(ops)
        self.total = len(ops)
        self.runner.start(0)

    @staticmethod
    def describe(op):
        """Format one script operation for the console."""
        if isinstance(op, tuple):
            address, data = op
            return f"{address << 1:02X}  {data.hex(' ').upper()}"
        return op if isinstance(op, str) else f"Delay {op} ms"

    def step(self):
        """Apply a bounded batch and yield to Qt between batches and delays."""
        changed = set()
        lines = []
        delay = 0
        for _ in range(64):
            op = next(self.pending, None)
            if op is None:
                self.pending = None
                lines.append(f"Mock run complete • {self.total} operations")
                break
            lines.append(self.describe(op))
            if isinstance(op, int):
                delay = min(op, 2147483647)
                break
            address, data = op
            self.bus.width = len(data) - 1
            self.bus.exchange(address, data)
            if address == self.model.slave:
                changed.add(int.from_bytes(data[:-1], "big"))
        self.log.appendPlainText("\n".join(lines))
        self.model.changed(changed)
        if self.pending is not None:
            self.runner.start(delay)

    def error(self, error):
        """Report a failed operation."""
        QMessageBox.warning(self, "AVES", str(error))


def main():
    """Launch Qt and open local GSV6221 fixtures when available."""
    app = QApplication(sys.argv)
    window = Workspace()
    folder = Path(__file__).resolve().parents[1] / "tests"
    xml = folder / "GSV6221_R1.xml"
    script = folder / "gsv6221_scripts.txt"
    if xml.exists():
        window.load_device(xml)
    if script.exists():
        window.load_script(script)
    window.statusBar().showMessage("Mock I²C  •  Offline")
    window.show()
    sys.exit(app.exec())


if __name__ == "__main__":
    main()
