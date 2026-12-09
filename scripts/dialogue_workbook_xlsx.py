"""Read and update the editable dialogue columns of an Excel or WPS workbook."""
from __future__ import annotations

import io
import posixpath
import re
from urllib.parse import unquote
from xml.dom import Node, minidom
from zipfile import BadZipFile, ZipFile

FIELDS = ("scene", "kind", "speaker", "zh", "en", "condition", "id", "base_zh", "base_en")
HEADINGS = ("剧情段落", "类型", "说话人", "中文", "英文", "出现条件", "定位编号", "上次中文", "上次英文")
COLUMNS = "BCDEFGHIJ"
ADDRESS = re.compile(r"([A-Z]+)([1-9]\d*)\Z")
ESCAPED = re.compile(r"_x([0-9A-Fa-f]{4})_")
MISSING = object()


def _elements(parent, name):
    return [child for child in parent.childNodes if child.nodeType == Node.ELEMENT_NODE
            and child.localName == name and child.namespaceURI == parent.namespaceURI]


def _one(parent, name, *, optional=False):
    items = _elements(parent, name)
    if len(items) == 1:
        return items[0]
    if not items and optional:
        return None
    raise ValueError(f"Excel XML 应有一个 {name}，实际为 {len(items)} 个。")


def _text(element):
    return "".join(c.data for c in element.childNodes if c.nodeType in (Node.TEXT_NODE, Node.CDATA_SECTION_NODE))


def _read_string(item):
    # A rich string splits visible characters into r/t runs. Ignore phonetic guides (rPh).
    texts = []
    for child in item.childNodes:
        if child.nodeType != Node.ELEMENT_NODE or child.namespaceURI != item.namespaceURI:
            continue
        if child.localName == "t":
            texts.append(_text(child))
        elif child.localName == "r":
            texts.append(_text(_one(child, "t")))
    return ESCAPED.sub(lambda m: chr(int(m[1], 16)), "".join(texts))


def _new(parent, name):
    qname = f"{parent.prefix}:{name}" if parent.prefix else name
    return parent.ownerDocument.createElementNS(parent.namespaceURI, qname)


def _string_element(parent, name, value):
    element = _new(parent, name)
    t = _new(parent, "t")
    # Keep literal escape-like text literal. Encode CR because XML normalizes raw CR.
    encoded = ESCAPED.sub(lambda m: "_x005F_" + m[0][1:], value)
    encoded = re.sub(r"[\x00-\x08\x0b-\x0d\x0e-\x1f]", lambda m: f"_x{ord(m[0]):04X}_", encoded)
    t.setAttributeNS("http://www.w3.org/XML/1998/namespace", "xml:space", "preserve")
    t.appendChild(parent.ownerDocument.createTextNode(encoded))
    element.appendChild(t)
    return element


def _relationships(archive, part):
    directory, basename = posixpath.split(part)
    rels = posixpath.join(directory, "_rels", basename + ".rels")
    rel_root = minidom.parseString(archive.read(rels)).documentElement
    targets = {}
    for rel in _elements(rel_root, "Relationship"):
        if rel.getAttribute("TargetMode") == "External":
            continue
        target = unquote(rel.getAttribute("Target"))
        path = posixpath.normpath(posixpath.join(directory, target)).lstrip("/")
        targets[rel.getAttribute("Id")] = (rel.getAttribute("Type").rsplit("/", 1)[-1], path)
    return targets


def _by_type(relationships, kind, *, optional=False):
    paths = [path for role, path in relationships.values() if role == kind]
    if optional and not paths:
        return None
    if len(paths) != 1:
        raise ValueError(f"Excel 工作簿包含 {len(paths)} 个 {kind} 部件。")
    return paths[0]


def _cell_value(cell, shared, location):
    if cell is None:
        return ""
    if _one(cell, "f", optional=True) is not None:
        raise ValueError(f"{location} 含有公式，请以纯文本保存。")
    kind = cell.getAttribute("t")
    val = _one(cell, "v", optional=True)
    if kind == "s":
        raw = _text(val) if val is not None else ""
        if not re.fullmatch(r"[0-9]+", raw) or int(raw) >= len(shared):
            raise ValueError(f"{location} 的共享字符串编号无效。")
        return shared[int(raw)]
    if kind == "inlineStr":
        item = _one(cell, "is", optional=True)
        return _read_string(item) if item is not None else ""
    if kind == "str":
        return ESCAPED.sub(lambda m: chr(int(m[1], 16)), _text(val)) if val is not None else ""
    if kind in ("", "n") and (val is None or _text(val) == ""):
        return ""
    raise ValueError(f"{location} 需要纯文本，当前单元格类型为 {kind or '数值'}。")


def _column_index(letters):
    index = 0
    for letter in letters:
        index = index * 26 + ord(letter) - ord("A") + 1
    return index


def _insert_cell(row, col, number):
    cell = _new(row, "c")
    cell.setAttribute("r", f"{col}{number}")
    following = next((c for c in _elements(row, "c")
                      if _column_index(ADDRESS.fullmatch(c.getAttribute("r"))[1]) > _column_index(col)), None)
    row.insertBefore(cell, following if following is not None else _one(row, "extLst", optional=True))
    return cell


def _set_cell(cell, value, sst, shared_index):
    # Keep the cell itself (style, metadata and extension elements) intact.
    shared = cell.getAttribute("t") == "s"
    for child in _elements(cell, "v") + _elements(cell, "is"):
        cell.removeChild(child)
    if shared:
        index = shared_index.get(value)
        if index is None:
            root = sst.documentElement
            index = len(_elements(root, "si"))
            root.insertBefore(_string_element(root, "si", value), _one(root, "extLst", optional=True))
            if root.hasAttribute("uniqueCount"):
                root.setAttribute("uniqueCount", str(index + 1))
            shared_index[value] = index
        item = _new(cell, "v")
        item.appendChild(cell.ownerDocument.createTextNode(str(index)))
    else:
        cell.setAttribute("t", "inlineStr")
        item = _string_element(cell, "is", value)
    cell.insertBefore(item, _one(cell, "extLst", optional=True))


def _sheet(document, name, shared, rows, result, sst, shared_index):
    sheet_data = _one(document.documentElement, "sheetData")
    headers_seen = False
    dirty = False
    seen_numbers = set()
    for row in _elements(sheet_data, "row"):
        raw_number = row.getAttribute("r")
        if not raw_number.isdecimal() or raw_number in seen_numbers:
            raise ValueError(f"{name} 的行号无效或重复：{raw_number}")
        seen_numbers.add(raw_number)
        number = int(raw_number)
        if number < 6:
            continue
        cells = {}
        for c in _elements(row, "c"):
            address = c.getAttribute("r")
            ref = ADDRESS.fullmatch(address)
            if not ref or int(ref[2]) != number or ref[1] in cells:
                raise ValueError(f"{name} 第 {number} 行含有无效或重复的单元格地址 {address}")
            cells[ref[1]] = c
        values = [_cell_value(cells.get(col), shared, f"{name}!{col}{number}") for col in COLUMNS]
        if number == 6:
            if tuple(values) != HEADINGS:
                raise ValueError(f"{name} 的第 6 行表头与对白工作簿不一致。")
            headers_seen = True
            continue
        if not any(values):
            continue
        for col, field, value in zip(COLUMNS, FIELDS, values):
            if field != "condition" and not value.strip():
                raise ValueError(f"{name}!{col}{number}（{HEADINGS[COLUMNS.index(col)]}）为空。")
        key = values[FIELDS.index("id")]
        if key in result:
            raise ValueError(f"{name}!H{number} 的定位编号重复：{key}")
        result[key] = dict(sheet=name, **dict(zip(FIELDS, values)))
        if rows is None:
            continue
        if key not in rows:
            raise ValueError(f"找不到 {name}!H{number} 对应的项目数据：{key}")
        for col, field, current in zip(COLUMNS, FIELDS, values):
            new = rows[key].get(field, MISSING)
            if not isinstance(new, str):
                raise ValueError(f"{key} 的 {field} 缺失或不是文本。")
            if new == current:
                continue
            target = cells[col] if col in cells else _insert_cell(row, col, number)
            _set_cell(target, new, sst, shared_index)
            dirty = True
    if not headers_seen:
        raise ValueError(f"{name} 缺少第 6 行表头。")
    return dirty


def _xml_bytes(document):
    return document.toxml(encoding="utf-8").replace(b"\r", b"&#13;")


def _process(data, rows):
    result = {}
    changed = {}
    with ZipFile(io.BytesIO(data)) as archive:
        if len(archive.namelist()) != len(set(archive.namelist())):
            raise ValueError("Excel 文件中存在重名的 ZIP 部件。")
        book = _by_type(_relationships(archive, ""), "officeDocument")
        rels = _relationships(archive, book)
        sheets = _one(minidom.parseString(archive.read(book)).documentElement, "sheets")
        shared_path = _by_type(rels, "sharedStrings", optional=True)
        sst = minidom.parseString(archive.read(shared_path)) if shared_path else None
        items = _elements(sst.documentElement, "si") if sst else []
        shared = [_read_string(item) for item in items]
        # Reuse only unformatted strings. Reusing another cell's rich runs would copy its font.
        shared_index = {text: i for i, (item, text) in enumerate(zip(items, shared)) if not _elements(item, "r")}
        initial_count = len(shared_index)
        for sheet in _elements(sheets, "sheet"):
            name = sheet.getAttribute("name")
            if name == "START.HERE":
                continue
            rel_id = next((attr.value for attr in sheet.attributes.values()
                           if attr.localName == "id" and (attr.namespaceURI or "").endswith("/relationships")), None)
            role, path = rels.get(rel_id, ("", ""))
            if role != "worksheet":
                raise ValueError(f"工作表 {name} 没有有效的 worksheet 关联。")
            doc = minidom.parseString(archive.read(path))
            if _sheet(doc, name, shared, rows, result, sst, shared_index):
                changed[path] = _xml_bytes(doc)
            doc.unlink()
        if len(shared_index) != initial_count:
            changed[shared_path] = _xml_bytes(sst)
        if not result:
            raise ValueError("工作簿没有包含台词的工作表。")
        if not changed:
            return result, data
        buf = io.BytesIO()
        with ZipFile(buf, "w") as dest:
            dest.comment = archive.comment
            for item in archive.infolist():
                dest.writestr(item, changed[item.filename] if item.filename in changed else archive.read(item))
    return result, buf.getvalue()


def read_workbook(data: bytes) -> dict[str, dict]:
    return _process(data, None)[0]


def refresh_workbook(data: bytes, rows: dict[str, dict]) -> bytes:
    return _process(data, rows)[1]
