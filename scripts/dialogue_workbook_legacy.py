"""Export dialogue-tree occurrences and stage edits in JSON and its two Lua sources."""
from __future__ import annotations

import json
import re
from collections import defaultdict
from pathlib import Path

# Branching trees have no single playthrough order. Use encounter order for modules,
# then each author's node order (including nodes inserted later with higher IDs).
MODULES = {
    "shufang_01_FROM_DOC": ("淑芬", "鸡舍", "淑芬"),
    "xiaojiZTT_e03_FROM_DOC": ("小鸡侦探团", "小鸡身后偷听", "小鸡侦探团"),
    "xiaojiZTT_01_FROM_DOC": ("小鸡侦探团", "鸡舍外", "小鸡侦探团"),
    "dahuang_01_FROM_DOC": ("大黄", "谷仓墙边", "大黄"),
    "wuya_01_FROM_DOC": ("乌鸦", "谷仓屋顶", "乌鸦"),
    "heimao_tree_01_FROM_DOC": ("大树", "大橡树下", "黑猫"),
    "heimao_03_FROM_DOC": ("黑猫", "橡树与红顶屋", "黑猫"),
    "laoshu_01_FROM_DOC": ("老鼠兄弟", "红顶屋墙缝", "老鼠兄弟"),
    "qingwa_01_FROM_DOC": ("悲伤蛙", "池塘", "悲伤蛙"),
    "wuniu_01_FROM_DOC": ("闪电蜗牛", "宽叶上", "闪电蜗牛"),
    "miaosu": ("环境互动", "农场调查点", ""),
}
DATA = Path("Assets/Resources/GameData/Dialogue")
STRING = r'"(?:\\.|[^"\\])*"'
NODE = r'DialogueConfig\s*\[\s*(?P<node_id>\d+)\s*\]\s*=\s*\{'
# Skip comments and quoted strings before recognizing assignment tokens.
LUA = re.compile(r'--\[\[.*?\]\]|--[^\r\n]*|(?P<header>\b' + NODE +
                 r')|\b(?P<field>Dialogue|Text)\s*=\s*(?P<literal>' + STRING + ')|' + STRING, re.S)
JSON_FIELD = re.compile(r'"(?P<field>Dialogue|Text)"\s*:\s*(?P<literal>' + STRING + ')|' + STRING)
MOUSE_SECTIONS = ((1, "0-A"), (20, "1-A"), (95, "1-hub"), (200, "1-D"), (210, "1-E"),
                  (250, "1-E-F"), (260, "1-E-A"), (270, "1-E-B"), (290, "1-E-C"),
                  (310, "1-G"), (320, "1-G-P"), (330, "1-G-A"), (340, "1-G-T"),
                  (350, "1-H"), (500, "1-B"), (600, "1-C"), (900, "NGPlus"))
# The editor copy predates four wording changes to the canonical environment tree.
# Accept only those specific old pairs when synchronizing the edited occurrence.
EDITOR_VARIANTS = {
    "legacy:miaosu:4:line": ("那个气味……这是什么东西？", "那个气味……垫着什么？"),
    "legacy:miaosu:7:line": ("几处被踩进的浅坑，旁边留有一个圆底压印，底部粘着带水草腥气的湿泥。",
                              "池塘近岸处有几处被踩进的浅坑，旁边留有一个圆底压印，底部粘着带水草腥气的湿泥。"),
    "legacy:miaosu:16:line": ("几枚浅浅的爪印，脚掌小而利。", "乌鸦巢前的木板边缘有几枚浅浅的爪印，脚掌小而利。"),
    "legacy:miaosu:21:line": ("一只空水桶，桶底粘着湿泥和细沙，有股池塘边的水草味。",
                               "倒扣着一只空水桶，桶底粘着湿泥和细沙，有股池塘边的水草味。"),
}


def _lua_path(root, module, folder):
    path = root / "Assets" / folder / "DialogueData"
    if module.endswith("_FROM_DOC"):
        path /= "FROM_DOC"
    return path / (module + ".lua")


def _lua_fields(text, module):
    """Index literal spans without rewriting comments, spacing, escapes or routing."""
    fields = {}
    node_id = None
    option_number = 0
    for match in LUA.finditer(text):
        if match.group("header"):
            node_id = int(match.group("node_id"))
            option_number = 0
            continue
        field = match.group("field")
        if node_id is None or not field:
            continue
        kind = "line"
        if field == "Text":
            option_number += 1
            kind = f"option:{option_number}"
        key = f"legacy:{module}:{node_id}:{kind}"
        if key in fields:
            raise ValueError(f"重复的 Lua 对话位置 {key}")
        fields[key] = match.span("literal")
    return fields


def _node_fields(module, node):
    # Match the actual serialization order even when Options precedes Dialogue.
    prefix = f"legacy:{module}:{node['id']}"
    for key, value in node.items():
        if key == "Dialogue":
            yield prefix + ":line", key, value, None
        elif key == "Options":
            for number, option in enumerate(value, 1):
                if "Text" in option:
                    yield f"{prefix}:option:{number}", "Text", option["Text"], option


def _section_titles(root, character):
    docs = root / "MissingEggDoc-main/docs"
    if not character:
        path = docs / "13-玩家线索与交互点总表.md"
        matches = r"^\|\s*(E\d+)\s*\|\s*([^|\n]+)"
    else:
        path = next((docs / "characters").glob(character + "*树状*.md"), None)
        matches = r"^#{3,4}\s+([^\s·]+)\s*·\s*(.+)$"
    if path is None or not path.exists():
        return {}
    return {k.replace("′", "'"): v.strip().replace("**", "")
            for k, v in re.findall(matches, path.read_text(encoding="utf-8"), re.M)}


def _condition(option):
    parts = []
    for field, conjunction in (("DisplayConditions", " 且 "), ("DisplayAnyConditions", " 或 ")):
        group = []
        for item in option.get(field, []):
            value = item.get("Value", True if item.get("VarType") == "bool" else 0)
            if isinstance(value, bool):
                value = "true" if value else "false"
            group.append(f"{item['VarName']} {item.get('Op', '=')} {value}")
        if group:
            parts.append(conjunction.join(group))
    return " 且 ".join(f"({part})" for part in parts) if len(parts) > 1 else "".join(parts)


def legacy_rows(root: Path) -> list[dict]:
    rows = []
    for module, (group, location, character) in MODULES.items():
        graph = json.loads((root / DATA / (module + ".txt")).read_bytes())
        nodes = {n["id"]: n for n in graph["nodes"]}
        titles = _section_titles(root, character)
        lua = _lua_path(root, module, "Data").read_text(encoding="utf-8-sig")
        order = {key: i for i, key in enumerate(_lua_fields(lua, module))}
        previous_mouse_id = 0
        ordered_nodes = sorted(nodes.values(), key=lambda n: order.get(f"legacy:{module}:{n['id']}:line", -1))
        for node in ordered_nodes:
            tag = re.split(r"[#@!]", node.get("DocTag", ""), 1)[0]
            if not tag and module == "laoshu_01_FROM_DOC":
                # Supplemental lines 911–917 were inserted into existing scenes.
                number = previous_mouse_id if 911 <= node["id"] <= 917 else node["id"]
                tag = next((name for lower, name in reversed(MOUSE_SECTIONS) if number >= lower), "")
            if not 911 <= node["id"] <= 917:
                previous_mouse_id = node["id"]
            description = titles.get(tag, "二周目" if tag.startswith("NGPlus") else "")
            scene = " · ".join(x for x in (location, tag, description) if x)
            for key, field, value, option in _node_fields(module, node):
                if not value:
                    continue
                name = "玩家" if option is not None else node.get("NpcName", "")
                speaker = {"玩家": "芦笛", "描述": "旁白"}.get(name, name)
                row = dict(id=key, group=group, scene=scene, kind="选项" if option else "对白",
                           speaker=speaker, zh=value, condition=_condition(option) if option else "")
                if option is not None:
                    # The game skips an identical player echo after selecting an option.
                    next_id = option.get("Next")
                    links = []
                    while next_id in nodes and len(links) < 8:
                        echo = nodes[next_id]
                        link = f"legacy:{module}:{next_id}:line"
                        if echo.get("NpcName") != "玩家" or echo.get("Dialogue") != value or link in links:
                            break
                        links.append(link)
                        next_id = echo.get("Next")
                    if links:
                        row["links"] = links
                rows.append(row)
    return rows


def _replace(text, spans, updates, path, *, editor=False, lua=False):
    replacements = []
    escaped_json = not lua and bool(re.search(r'\\u[0-9a-fA-F]{4}', text))
    for key, (before, after) in updates.items():
        if key not in spans:
            raise ValueError(f"{path} 缺少对话位置 {key}")
        start, end = spans[key]
        old_token = text[start:end]
        original = json.loads(old_token)
        if original != before and not (editor and EDITOR_VARIANTS.get(key) == (before, original)):
            raise ValueError(f"{path} 中 {key} 的中文已变更，请重新导出后合并改动。")
        if lua:
            # The project's Lua data reader supports the same newline/tab/quote escapes as JSON.
            token = json.dumps(after, ensure_ascii=False)
        else:
            token = json.dumps(after, ensure_ascii=escaped_json)
            token = re.sub(r'(?<!\\)\\u([0-9a-f]{4})', lambda m: "\\u" + m[1].upper(), token)
        replacements.append((start, end, token))
    for start, end, token in sorted(replacements, reverse=True):
        text = text[:start] + token + text[end:]
    return text.encode("utf-8")


def stage_legacy(root: Path, updates: dict[str, tuple[str, str]]) -> dict[Path, bytes]:
    """Stage changed graph files. Caller passes all edits including linked echo rows."""
    grouped = defaultdict(dict)
    for key, edit in updates.items():
        parts = key.split(":")
        if len(parts) < 4 or parts[0] != "legacy" or parts[1] not in MODULES:
            raise ValueError(f"未知的旧版对话位置 {key}")
        grouped[parts[1]][key] = edit
    files = {}
    for module, edits in grouped.items():
        path = root / DATA / (module + ".txt")
        text = path.read_bytes().decode("utf-8")
        graph = json.loads(text.lstrip("\ufeff"))
        fields = [entry for n in graph["nodes"] for entry in _node_fields(module, n)]
        matches = [m for m in JSON_FIELD.finditer(text) if m.group("field")]
        if len(matches) != len(fields):
            raise ValueError(f"无法匹配 {path} 的台词与选项位置")
        spans = {}
        for (key, field, value, _), match in zip(fields, matches):
            if match.group("field") != field or json.loads(match.group("literal")) != value:
                raise ValueError(f"无法匹配 {path} 中的位置 {key}")
            spans[key] = match.span("literal")
        files[path] = _replace(text, spans, edits, path)
        for folder in ("Data", "Editor"):
            path = _lua_path(root, module, folder)
            text = path.read_bytes().decode("utf-8")
            files[path] = _replace(text, _lua_fields(text, module), edits, path,
                                   editor=folder == "Editor", lua=True)
    return files
