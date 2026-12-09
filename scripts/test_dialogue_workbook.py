"""Exercise the shipped Excel workbook and importer on private copies of game assets."""
import hashlib
import io
import json
import re
import shutil
import tempfile
import unittest
from collections import defaultdict
from contextlib import redirect_stdout
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

import dialogue_workbook as importer
from dialogue_workbook_xlsx import read_workbook

ROOT = Path(__file__).resolve().parents[1]
NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"


def edit_cells(path, edits, reverse_sheet_of=None):
    """Simulate changing visible Excel cells (and sorting whole table rows). Leave baselines alone."""
    applied = set()
    output = io.BytesIO()
    sorted_rows = False
    with ZipFile(path) as source, ZipFile(output, "w") as dest:
        shared = []
        if "xl/sharedStrings.xml" in source.namelist():
            strings = ET.fromstring(source.read("xl/sharedStrings.xml"))
            shared = ["".join(item.itertext()) for item in strings.findall(NS + "si")]
        for info in source.infolist():
            data = source.read(info)
            if re.fullmatch(r"xl/worksheets/sheet\d+\.xml", info.filename):
                sheet = ET.fromstring(data)
                sheet_data = sheet.find(NS + "sheetData")
                rows = [r for r in sheet_data.findall(NS + "row") if int(r.get("r")) > 6]
                changed = sort = False
                for row in rows:
                    cells = {cell.get("r").rstrip("0123456789"): cell for cell in row.findall(NS + "c")}
                    if "H" not in cells:
                        continue
                    key_cell = cells["H"]
                    key = "".join(key_cell.itertext())
                    if key_cell.get("t") == "s":
                        key = shared[int(key)]
                    sort |= key == reverse_sheet_of
                    for col, text in edits.get(key, {}).items():
                        cell = cells[col]
                        for child in list(cell):
                            cell.remove(child)
                        cell.set("t", "inlineStr")
                        ET.SubElement(ET.SubElement(cell, NS + "is"), NS + "t").text = text
                        applied.add((key, col))
                        changed = True
                if sort:
                    numbers = [r.get("r") for r in rows]
                    for row in rows:
                        sheet_data.remove(row)
                    for number, row in zip(numbers, reversed(rows)):
                        row.set("r", number)
                        for cell in row.findall(NS + "c"):
                            cell.set("r", cell.get("r").rstrip("0123456789") + number)
                        sheet_data.append(row)
                    sorted_rows = True
                if changed or sort:
                    data = ET.tostring(sheet, encoding="utf-8", xml_declaration=True)
            dest.writestr(info, data)
    expected = {(key, col) for key, cols in edits.items() for col in cols}
    if applied != expected or bool(reverse_sheet_of) != sorted_rows:
        raise AssertionError("Test failed to locate worksheet cells or table to sort")
    path.write_bytes(output.getvalue())


def snapshot(root):
    return {p.relative_to(root): hashlib.sha256(p.read_bytes()).digest()
            for p in root.rglob("*") if p.is_file()}


class WorkbookImportTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.book = self.root / importer.BOOK
        for pattern in (
            importer.BOOK.as_posix(), "Assets/Resources/GameData/linear_case.json",
            "Assets/Resources/GameData/Dialogue/*.txt", "Assets/Resources/Localization/catalog.json",
            "Assets/Localization/Source/*.txt", "Assets/Localization/Tables/Dialogue*.asset",
            "Assets/Data/DialogueData/**/*.lua", "Assets/Editor/DialogueData/**/*.lua",
            "Assets/Scripts/Runtime/Linear/LinearCase.cs", "Assets/Scripts/Runtime/Linear/CaseView.cs",
            "Assets/Scripts/Runtime/UI/BookController.Linear.cs", "Assets/MiniGameSystem/Data/MiniGameContents.cs",
            "MissingEggDoc-main/docs/characters/*树状*.md", "MissingEggDoc-main/docs/13-玩家线索与交互点总表.md",
        ):
            for src in ROOT.glob(pattern):
                dest = self.root / src.relative_to(ROOT)
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(src, dest)
        self.rows, _ = importer.collect(self.root)

    def run_import(self, apply=True):
        with redirect_stdout(io.StringIO()):
            importer.run(self.root, self.book, apply)

    def test_unedited_workbook_matches_game_and_no_op_is_byte_identical(self):
        saved = read_workbook(self.book.read_bytes())
        self.assertEqual(saved.keys(), self.rows.keys())
        for key, row in self.rows.items():
            for field in ("zh", "en", "speaker", "scene", "kind", "condition"):
                self.assertEqual(row[field], saved[key][field], (key, field))
        baseline = snapshot(self.root)
        self.run_import(False)
        self.run_import()
        self.assertEqual(baseline, snapshot(self.root))

    def test_sorted_linear_row_shared_translation_and_repeated_edits(self):
        target = "linear:mouseDoor:lines:0"
        before = self.rows[target]["zh"]
        source = self.root / "Assets/Resources/GameData/linear_case.json"
        initial = json.loads(source.read_bytes())
        groups = defaultdict(list)
        for row in self.rows.values():
            groups[row["zh"]].append(row["id"])
        shared = next(keys for zh, keys in groups.items() if len(keys) >= 2 and zh != before)

        edit_cells(self.book, {
            target: {"E": '从这里看，“门”就在那儿。', "F": 'Look here. See the "door"?'},
            shared[0]: {"F": "A shared revised translation."},
        }, reverse_sheet_of=target)
        check_snapshot = snapshot(self.root)
        self.run_import(False)
        self.assertEqual(check_snapshot, snapshot(self.root))
        self.run_import()
        refreshed = read_workbook(self.book.read_bytes())
        for key in shared:
            self.assertEqual("A shared revised translation.", refreshed[key]["en"])
            self.assertEqual(refreshed[key]["en"], refreshed[key]["base_en"])
        actions = {a["id"]: a for a in json.loads(source.read_bytes())["actions"]}
        edited = actions["mouseDoor"]["lines"][0]
        self.assertEqual('[!catDoor]鼠弟　从这里看，“门”就在那儿。', edited)
        self.assertIn(edited, actions["mouseDoor"]["notes"])
        original_branch = next(a for a in initial["actions"] if a["id"] == "mouseDoor")
        self.assertEqual(original_branch["lines"][1], actions["mouseDoor"]["lines"][1])

        after_first = snapshot(self.root)
        self.run_import()
        self.assertEqual(after_first, snapshot(self.root))
        edit_cells(self.book, {target: {"E": "从这里能看清那扇门。"}})
        self.run_import()
        row = read_workbook(self.book.read_bytes())[target]
        self.assertEqual("从这里能看清那扇门。", row["base_zh"])
        self.assertEqual('Look here. See the "door"?', row["base_en"])

    def test_tree_option_echo_and_both_lua_sources(self):
        row = next(r for r in self.rows.values() if r.get("links"))
        key = row["id"]
        edit_cells(self.book, {key: {"E": '再说说“那天”的事情。', "F": 'Tell me about "that day" again.'}})
        self.run_import()
        latest, _ = importer.collect(self.root)
        saved = read_workbook(self.book.read_bytes())
        linked = [key] + row["links"]
        for k in linked:
            self.assertEqual('再说说“那天”的事情。', latest[k]["zh"])
            self.assertEqual('Tell me about "that day" again.', saved[k]["base_en"])
        module = key.split(":")[1]
        for folder in ("Data", "Editor"):
            path, = (self.root / "Assets" / folder / "DialogueData").rglob(module + ".lua")
            self.assertGreaterEqual(path.read_text().count('再说说“那天”的事情。'), len(linked))

    def test_conflicting_translation_and_stale_source_do_not_write(self):
        key = "linear:commission:after:0"
        other = "linear:commission:lines:0"
        original_book = self.book.read_bytes()
        edit_cells(self.book, {key: {"E": self.rows[other]["zh"], "F": "Incompatible gloss."}})
        before = snapshot(self.root)
        with self.assertRaisesRegex(ValueError, "译文"):
            self.run_import()
        self.assertEqual(before, snapshot(self.root))

        self.book.write_bytes(original_book)
        edit_cells(self.book, {
            key: {"E": "你听到了吗？再听一遍。", "F": "Listen again."},
            other: {"E": "你听到了吗？再听一遍。", "F": "Did you hear that?"},
        })
        before = snapshot(self.root)
        with self.assertRaisesRegex(ValueError, "两种英文"):
            self.run_import()
        self.assertEqual(before, snapshot(self.root))

        self.book.write_bytes(original_book)
        edit_cells(self.book, {key: {"F": "An independent translation from the game team."}})
        self.run_import()
        self.book.write_bytes(original_book)
        edit_cells(self.book, {key: {"F": "An older draft edited by somebody else."}})
        before = snapshot(self.root)
        with self.assertRaisesRegex(ValueError, "改动"):
            self.run_import()
        self.assertEqual(before, snapshot(self.root))


if __name__ == "__main__":
    unittest.main()
