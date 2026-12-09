#!/usr/bin/env python3
"""Check or apply the bilingual dialogue workbook. Run from any directory."""
from __future__ import annotations

import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
from collections import defaultdict
from contextlib import contextmanager
from pathlib import Path
from zipfile import BadZipFile

from dialogue_workbook_legacy import legacy_rows, stage_legacy
from dialogue_workbook_locale import CATALOG, stage_locale
from dialogue_workbook_sources import linear_rows, stage_linear

ROOT = Path(__file__).resolve().parents[1]
BOOK = Path("docs/对白编辑/角色对白.xlsx")

# In reading order, following the chapter boundaries of the B (sheep) script.
CHAPTERS = {
    "第一章 鸡舍里有水怪": """commission chicksMeet mouseChicks mouseEaves chickCharcoal chickDown chickEaves
        chicksMonster mouseSound frogMeet frogWords pondPrint emptyKennel dogWakeLook dogWitness roofLook""",
    "第二章 乌鸦的宝贝": """wallInspect mouseLaunch dogCall henRemedy chickRemedy mouseRemedy waterTaken dogSober applePulp
        ladderBorrow ladderSet crowCall1 crowCall2 roofGlint napSpot burnSpot crowMeet nestPrint
        nestBead nestOtherFur nestBlackFur stoneSketch crowBurn mouseDrawing chicksConfess""",
    "第三章 白粉坑里的蹄印": """henSketch windowTracks eggBoard daisyGuess greyFeather cuihuaFeather
        mouseEavesCorner pigeonTalk pitHoof sheepStep mousePit mudFeather daisyAdmits bootsHeard dogTrail bridgeStep""",
    "第四章 红顶屋的房客": """dogDoor doorTried mouseDoor catDoor catBowl catFur catMarks catReveal catTasks mouseBoots
        bucketFound bootsFound bucketTold bootsTold caseTold greenSeen frogStart frogRound1
        frogRound2 frogRound3 paidFrog frogShortcut fishTaken fishGiven catNap catStone mouseFishTease
        windowOpen dogGoodLuck catCall1 catCall2 comicDone""",
    "尾声 回鸡舍看看": """caseClosed chicksEnd dogEnd catEndSecret catEndDirect catEndKnown
        frogEnd crowEnd snailEnd mouseLeaf mouseAfterCrow""",
    "跨章闲聊": "mouseHail snailHello",
}


def collect(root):
    catalog = json.loads((root / CATALOG).read_bytes())
    translations = {pair["zh"]: pair["en"] for pair in catalog["lines"]}
    chapters = list(CHAPTERS)
    positions = {action: (chapter, i) for chapter, names in CHAPTERS.items()
                 for i, action in enumerate(names.split())}
    ordered = []
    for row in linear_rows(root):
        source, action, field, *_ = row["id"].split(":")
        if source == "linear":
            if action not in positions:
                raise ValueError(f"请为新增的剧情 {action} 指定章节。")
            chapter, position = positions[action]
            if action == "comicDone" and field == "after":
                chapter, position = chapters[4], -1
        else:
            # Topic-specific offers belong with the conversation where they appear.
            topic = {"frogRetry": "frogRound3", "feeOffer": "paidFrog",
                     "mouseSound": "mouseSound", "mouseChicks": "mouseChicks"}.get(action)
            chapter, position = positions[topic] if topic else (chapters[5], 100)
        row["sheet"] = chapter
        ordered.append((chapters.index(chapter), position, row))
    rows = [item[2] for item in sorted(ordered, key=lambda item: item[:2])]
    for row in legacy_rows(root):
        row["sheet"] = "旧版分支对白"
        rows.append(row)
    result = {}
    for row in rows:
        key = row["id"]
        if key in result or not row["speaker"]:
            raise ValueError(f"对白位置重复或缺少说话人：{key}")
        row["en"] = translations.get(row["zh"], "")
        if not row["en"]:
            raise ValueError(f"{row['scene']} 的台词缺少英文：{row['zh']}")
        result[key] = row
    return result, translations


def plan(saved, current, translations):
    if saved.keys() != current.keys():
        missing = sorted(current.keys() - saved.keys())
        extra = sorted(saved.keys() - current.keys())
        raise ValueError(f"工作表和游戏的台词行不一致。缺少 {missing[:4]}，多出 {extra[:4]}。"
                         "请恢复误删的行或重新导出。")

    linked = defaultdict(set)
    edits = {}
    for key, source in current.items():
        for other in source.get("links", []):
            linked[key].add(other)
            linked[other].add(key)
        row = saved[key]
        for field in ("sheet", "speaker", "kind"):
            if source[field] != row[field]:
                raise ValueError(f"{key} 的章节、说话人或类型与游戏不符。请只改中文和英文。")
        for field in ("zh", "en"):
            value = row[field]
            if value == row["base_" + field]:
                continue
            if not value.strip() or value.strip() != value or len(value.splitlines()) != 1:
                raise ValueError(f"{row['sheet']} / {row['scene']}：请填写单行台词，去掉首尾空白。")
            if (source[field] not in (row["base_" + field], value)
                    or source["zh"] not in (row["base_zh"], row["zh"])):
                raise ValueError(f"游戏里这句已被改动，请先合并两处修改：{key}（{source['zh']}）")
            edits[key, field] = value

    # Player choice buttons and their repeated spoken lines must continue to match.
    pending = list(edits)
    while pending:
        key, field = pending.pop()
        for other in linked[key]:
            if (other, field) in edits:
                if edits[other, field] != edits[key, field]:
                    raise ValueError(f"同一选项的按钮和复述有两个版本：{key} / {other}")
            else:
                edits[other, field] = edits[key, field]
                pending.append((other, field))

    updates, pairs = {}, {}
    for key, row in current.items():
        if (key, "zh") not in edits and (key, "en") not in edits:
            continue
        zh = edits.get((key, "zh"), row["zh"])
        en = edits.get((key, "en"), row["en"])
        if zh != row["zh"]:
            updates[key] = (row["zh"], zh)
            if zh in translations and translations[zh] != en:
                raise ValueError(f"“{zh}”已有另一种英文译文。请使用现有译文或区分中文措辞。")
        if zh in pairs and pairs[zh] != en:
            raise ValueError(f"同一句中文填了两种英文：{zh}")
        pairs[zh] = en
    return updates, pairs


@contextmanager
def import_lock(directory):
    lock = directory / ".dialogue-import.lock"
    try:
        lock.mkdir()
    except FileExistsError:
        raise ValueError(f"另一项导入正在进行。若上次导入已异常退出，请检查后移除 {lock}。") from None
    try:
        yield
    finally:
        lock.rmdir()


def replace(path, data):
    handle = tempfile.NamedTemporaryFile(dir=path.parent, delete=False)
    temporary = Path(handle.name)
    try:
        with handle:
            handle.write(data)
        shutil.copymode(path, temporary)
        os.replace(temporary, path)
    finally:
        temporary.unlink(missing_ok=True)


def run(root, book, apply):
    from dialogue_workbook_xlsx import read_workbook, refresh_workbook

    if apply and (book.with_name("~$" + book.name)).exists():
        raise ValueError("请先在 Excel 里保存并关闭对白表，再导入。")
    original = book.read_bytes()
    saved = read_workbook(original)
    current, translations = collect(root)
    updates, pairs = plan(saved, current, translations)
    files = stage_linear(root, updates)
    files.update(stage_legacy(root, {k: v for k, v in updates.items() if k.startswith("legacy:")}))
    files.update(stage_locale(root, pairs))
    changed_en = {z for z, e in pairs.items() if translations.get(z) != e}
    affected = sum(pairs.get(updates.get(k, (None, r["zh"]))[1], r["en"]) != r["en"]
                   for k, r in current.items())
    print(f"已核对 {len(current)} 行。中文修改 {len(updates)} 处，英文词条更新 {len(changed_en)} 条，"
          f"影响英文显示 {affected} 处。")
    if not apply:
        return
    backups = {path: path.read_bytes() for path in files}
    written = []
    try:
        for path, data in files.items():
            replace(path, data)
            written.append(path)
        latest, _ = collect(root) if files else (current, translations)
        for key, row in latest.items():
            expected = updates.get(key, (None, current[key]["zh"]))[1]
            if row["zh"] != expected or row["en"] != pairs.get(expected, current[key]["en"]):
                raise ValueError(f"写入后核对失败：{key}")
            row.update(base_zh=row["zh"], base_en=row["en"])
        if book.read_bytes() != original:
            raise ValueError("导入期间工作簿发生了修改，请保存关闭后重试。")
        refreshed = refresh_workbook(original, latest)
        if refreshed != original:
            replace(book, refreshed)
    except BaseException:
        for path in reversed(written):
            replace(path, backups[path])
        raise
    print("对白和工作簿已同步，可以继续编辑同一份表。" if files or refreshed != original else "对白与工作簿已一致。")


def export(root, book):
    if book.exists():
        raise ValueError(f"请给新导出的表选一个新文件名，已有工作簿保存在 {book}。")
    rows, _ = collect(root)
    bundled = Path.home() / ".cache/codex-runtimes/codex-primary-runtime/dependencies/node"
    node = bundled / "bin/node"
    if not node.is_file():
        node = shutil.which("node")
    if not node:
        raise ValueError("重新导出需要 Node.js、@oai/artifact-tool 和 jszip。")
    env = os.environ.copy()
    if (bundled / "node_modules").is_dir():
        env["NODE_PATH"] = os.pathsep.join(filter(None, [str(bundled / "node_modules"), env.get("NODE_PATH")]))
    book.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=book.parent) as tmp:
        source = Path(tmp) / "rows.json"
        output = Path(tmp) / "dialogue.xlsx"
        source.write_text(json.dumps(list(rows.values()), ensure_ascii=False), encoding="utf-8")
        subprocess.run([node, root / "scripts/build_dialogue_workbook.mjs", source, output], env=env, check=True)
        from dialogue_workbook_xlsx import read_workbook
        saved = read_workbook(output.read_bytes())
        if saved.keys() != rows.keys() or any(
                saved[k][field] != r[field] for k, r in rows.items()
                for field in ("sheet", "scene", "kind", "speaker", "zh", "en", "condition")):
            raise ValueError("导出的台词与源数据不符。")
        os.link(output, book)
    print(f"已导出 {len(rows)} 行对白到 {book}。")


def main():
    parser = argparse.ArgumentParser(description="检查或导入 Excel 对白润色稿")
    parser.add_argument("action", choices=("check", "apply", "export"))
    parser.add_argument("workbook", nargs="?", type=Path, help="工作簿路径。export 需要一个新的文件名。")
    args = parser.parse_args()
    if args.action == "export" and not args.workbook:
        parser.error("请提供新工作簿的保存路径。")
    book = (args.workbook or ROOT / BOOK).resolve()
    if args.action == "export":
        export(ROOT, book)
        return
    if args.action == "apply":
        with import_lock((ROOT / BOOK).parent):
            run(ROOT, book, True)
    else:
        run(ROOT, book, False)


if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, BadZipFile, KeyError, subprocess.CalledProcessError) as exc:
        sys.exit(f"对白导入未完成。{exc}")
