"""Stage a dialogue translation across the runtime catalog, text sources and Unity tables."""
from __future__ import annotations

import json
import re
from pathlib import Path


CATALOG = Path("Assets/Resources/Localization/catalog.json")
SOURCE = Path("Assets/Localization/Source")
TABLES = Path("Assets/Localization/Tables")


def _unique(mapping, key, value, path):
    if key in mapping:
        raise ValueError(f"{path}: duplicate entry {key!r}")
    mapping[key] = value


def _quoted(text):
    return json.dumps(text, ensure_ascii=False)


def _scalar(text):
    # Unity wraps long plain and quoted scalars across indented lines.
    if text.startswith('"'):
        text = re.sub(r"\\\n +", "", text)
    text = re.sub(r"\n +", " ", text)
    if text.startswith("'") and text.endswith("'"):
        return text[1:-1].replace("''", "'")
    if not text.startswith('"'):
        return text
    # Unity may use YAML's \x and \U escapes in addition to JSON-style escapes.
    def escape(match):
        s = match.group()
        if s.startswith(("\\x", "\\U")):
            return json.dumps(chr(int(s[2:], 16)))[1:-1]
        return s
    return json.loads(re.sub(r"\\(?:x[0-9a-fA-F]{2}|U[0-9a-fA-F]{8}|.)", escape, text))


class _UnityTable:
    def __init__(self, path, text, shared=False):
        self.text = text
        self.field = "m_Key" if shared else "m_Localized"
        section = "m_Entries" if shared else "m_TableData"
        start = re.search(rf"^  {section}:\n", text, re.M)
        if not start:
            raise ValueError(f"{path}: missing {section}")
        end = re.search(r"^  \w+:", text[start.end():], re.M)
        self.end = start.end() + end.start() if end else len(text)
        entries = text[start.end():self.end]
        self.values = {}
        self.spans = {}
        row = re.compile(
            rf"^  - m_Id: (\d+)\n    {self.field}: ([^\n]*(?:\n      [^\n]+)*)\n(?=    m_Metadata:)",
            re.M,
        )
        matches = list(row.finditer(entries))
        if len(matches) != len(re.findall(r"^  - ", entries, re.M)) or not matches:
            raise ValueError(f"{path}: unexpected Unity table layout")
        for match in matches:
            key_id = int(match[1])
            try:
                value = _scalar(match[2])
            except ValueError as exc:
                raise ValueError(f"{path}: invalid {self.field} at ID {key_id}") from exc
            _unique(self.values, key_id, value, path)
            self.spans[key_id] = tuple(start.end() + n for n in match.span(2))

    def render(self, changes, additions):
        patches = [(self.spans[i], _quoted(value)) for i, value in changes.items()]
        rows = "".join(
            f"  - m_Id: {i}\n    {self.field}: {_quoted(value)}\n    m_Metadata:\n      m_Items: []\n"
            for i, value in additions.items()
        )
        patches.append(((self.end, self.end), rows))
        text = self.text
        for (start, end), value in sorted(patches, reverse=True):
            text = text[:start] + value + text[end:]
        return text


def _validate_text(value, label):
    if not isinstance(value, str) or not value.strip() or value.splitlines() != [value]:
        raise ValueError(f"{label} must contain a nonempty single line: {value!r}")
    if any(ord(c) < 32 and c != "\t" for c in value):
        raise ValueError(f"{label} contains a control character: {value!r}")


def stage_locale(root: Path, pairs: dict[str, str]) -> dict[Path, bytes]:
    """Validate the current locale files and return changed bytes without writing to disk."""
    for zh, en in pairs.items():
        _validate_text(zh, "Chinese key")
        _validate_text(en, "English translation")

    originals = {}
    endings = {}
    boms = {}
    def read(relative):
        path = root / relative
        originals[path] = path.read_bytes()
        boms[path] = originals[path].startswith(b"\xef\xbb\xbf")
        text = originals[path].decode("utf-8-sig")
        endings[path] = "\r\n" if "\r\n" in text else "\n"
        if "\r" in text.replace("\r\n", "") or ("\r\n" in text and re.search(r"(?<!\r)\n", text)):
            raise ValueError(f"{path}: mixed line endings")
        return text.replace("\r\n", "\n")

    catalog_text = read(CATALOG)
    catalog = json.loads(catalog_text)
    catalog_rows = {}
    for row in catalog["lines"]:
        _unique(catalog_rows, row["zh"], row, CATALOG)

    zh_source = SOURCE / "dialogue_zh.txt"
    en_source = SOURCE / "dialogue_en.txt"
    source_text = [read(path) for path in (zh_source, en_source)]
    sources = [text.splitlines() for text in source_text]
    if len(sources[0]) != len(sources[1]):
        raise ValueError(f"{SOURCE}: Chinese/English row count differs")
    source_rows = {}
    for i, (zh, en) in enumerate(zip(*sources)):
        _unique(source_rows, zh, i, zh_source)
        if zh not in catalog_rows or catalog_rows[zh]["en"] != en:
            raise ValueError(f"{SOURCE}: row {i+1} disagrees with the catalog: {zh!r}")

    shared_path = TABLES / "Dialogue Shared Data.asset"
    en_path = TABLES / "Dialogue_en.asset"
    zh_path = TABLES / "Dialogue_zh-hans.asset"
    shared = _UnityTable(shared_path, read(shared_path), shared=True)
    english = _UnityTable(en_path, read(en_path))
    chinese = _UnityTable(zh_path, read(zh_path))
    ids = {}
    if shared.values.keys() != english.values.keys() or shared.values.keys() != chinese.values.keys():
        raise ValueError(f"{TABLES}: dialogue tables disagree on IDs")
    for i, zh in shared.values.items():
        _unique(ids, zh, i, shared_path)
        if zh not in catalog_rows or chinese.values[i] != zh or english.values[i] != catalog_rows[zh]["en"]:
            raise ValueError(f"{TABLES}: ID {i} disagrees with the catalog: {zh!r}")
    if catalog_rows.keys() != ids.keys():
        raise ValueError(f"{TABLES}: catalog keys missing from shared table: {sorted(catalog_rows.keys() - ids.keys())!r}")

    changed = {zh: en for zh, en in pairs.items() if zh not in ids or en != english.values[ids[zh]]}
    if not changed:
        return {}
    english_updates, new_keys, new_en = {}, {}, {}
    next_id = max(shared.values) + 1
    for zh, en in changed.items():
        if zh in ids:
            catalog_rows[zh]["en"] = en
            english_updates[ids[zh]] = en
            # Several legacy prompt/intel keys intentionally live only in the runtime catalog and tables.
            if zh in source_rows:
                sources[1][source_rows[zh]] = en
        else:
            catalog["lines"].append({"zh": zh, "en": en})
            sources[0].append(zh)
            sources[1].append(en)
            new_keys[next_id], new_en[next_id] = zh, en
            next_id += 1

    # Only replace the lines array. Other catalog content and its formatting belong to the UI.
    lines_start = re.search(r'^  "lines": (\[)', catalog_text, re.M)
    if not lines_start:
        raise ValueError(f"{CATALOG}: missing formatted lines array")
    pos = lines_start.start(1)
    _, length = json.JSONDecoder().raw_decode(catalog_text[pos:])
    array = json.dumps(catalog["lines"], ensure_ascii=False, indent=2).replace("\n", "\n  ")
    rendered = {CATALOG: catalog_text[:pos] + array + catalog_text[pos+length:],
                shared_path: shared.render({}, new_keys), zh_path: chinese.render({}, new_keys),
                en_path: english.render(english_updates, new_en)}
    for path, rows, old in zip((zh_source, en_source), sources, source_text):
        rendered[path] = "\n".join(rows) + ("\n" if old.endswith("\n") else "")

    result = {}
    for relative, text in rendered.items():
        path = root / relative
        blob = text.replace("\n", endings[path]).encode("utf-8-sig" if boms[path] else "utf-8")
        if blob != originals[path]:
            result[path] = blob
    return result


def _self_test():
    import shutil
    from tempfile import TemporaryDirectory

    project = Path(__file__).resolve().parents[1]
    with TemporaryDirectory() as tmp:
        root = Path(tmp)
        for relative in (CATALOG, SOURCE / "dialogue_en.txt", SOURCE / "dialogue_zh.txt",
                         TABLES / "Dialogue Shared Data.asset", TABLES / "Dialogue_en.asset",
                         TABLES / "Dialogue_zh-hans.asset"):
            (root / relative).parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(project / relative, root / relative)
        src_en = root / SOURCE / "dialogue_en.txt"
        src_zh = root / SOURCE / "dialogue_zh.txt"
        shared_path = root / TABLES / "Dialogue Shared Data.asset"
        en_path = root / TABLES / "Dialogue_en.asset"
        old_shared = _UnityTable(shared_path, shared_path.read_text(), True)
        old_en = _UnityTable(en_path, en_path.read_text())
        # Exercise editing a Unity-folded string and appending a new key in the same import.
        keys = set(src_zh.read_text().splitlines())
        wrapped = next(i for i, (a, b) in old_en.spans.items()
                       if "\n" in old_en.text[a:b] and old_shared.values[i] in keys)
        key = old_shared.values[wrapped]
        pairs = {key: '''"It's late," she said.''', "（测试）🐈": r"A note at C:\farm"}
        assert not stage_locale(root, {key: old_en.values[wrapped]})
        staged = stage_locale(root, pairs)
        assert len(staged) == 6
        assert (b"\r\n" in staged[src_en]) == (b"\r\n" in src_en.read_bytes())
        assert src_zh.read_bytes() in staged[src_zh]
        for path, blob in staged.items():
            path.write_bytes(blob)
        assert not stage_locale(root, pairs)
        new_shared = _UnityTable(shared_path, shared_path.read_text(), True)
        assert old_shared.values.items() <= new_shared.values.items()
        assert len(new_shared.values) == len(old_shared.values) + 1
        assert _UnityTable(en_path, en_path.read_text()).values[wrapped] == pairs[key]

        # Runtime-only legacy entries keep their original ID and do not grow the paired text sources.
        only_runtime = next(k for k in old_shared.values.values() if k not in keys)
        assert set(stage_locale(root, {only_runtime: "Updated legacy text"})) == {root / CATALOG, en_path}
        src_en.write_bytes(src_en.read_bytes().replace(b'"It\'s late,"', b'"It\'s early,"', 1))
        try:
            stage_locale(root, pairs)
        except ValueError as err:
            assert "disagrees with the catalog" in str(err)
        else:
            raise AssertionError("Inconsistent source was accepted")


if __name__ == "__main__":
    import argparse

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true", required=True)
    parser.parse_args()
    _self_test()
    print("Dialogue locale staging checks passed.")
