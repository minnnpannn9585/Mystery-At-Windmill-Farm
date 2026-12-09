"""Read and stage editable dialogue in the linear case and its ambient conversations."""

import json
import re
from pathlib import Path

CASE = Path("Assets/Resources/GameData/linear_case.json")
RUNTIME = Path("Assets/Scripts/Runtime")
LINEAR = RUNTIME / "Linear/LinearCase.cs"
VIEW = RUNTIME / "Linear/CaseView.cs"
BOOK = RUNTIME / "UI/BookController.Linear.cs"
CARDS = Path("Assets/MiniGameSystem/Data/MiniGameContents.cs")
SPOKEN = ("lines", "after", "wrong")
FIELDS = ("label", "lines", "question", "answers", "wrong", "after")
KINDS = dict(label="互动选项", lines="对白", after="事后对白", question="提问",
             answers="回答选项", wrong="答错回应")
PREFIX = re.compile(r"^(?:\[[^\]]+\]\s*)+")
STRING = r'"(?:[^"\\]|\\.)*"'
IDLE_CASE = re.compile(rf'case\s+"([^"]+)":\s*return\s+((?:{STRING}|[^";])+);')
AUTO_SCENES = {"caseTold": "向黑猫汇报道具线索", "windowOpen": "黑猫打开阁楼窗"}
DOG_IDLE = ("大黄尚未醒酒", "已画白石速写，小鸡尚未坦白", "小鸡已坦白，尚未听见靴声或追踪蛋味", "其余时候")


def _read(path):
    # Keep original line endings and the optional BOM in C# source.
    return path.read_bytes().decode("utf-8")


def _split(raw):
    match = PREFIX.match(raw)
    guard = match.group() if match else ""
    name, separator, body = raw[len(guard):].partition("　")
    return (guard, name, body) if separator else (guard, "描述", name)


def _gates(action, titles):
    clauses = []
    for key, title in (("requires", "已完成"), ("any", "至少完成"),
                       ("until", "以下均未完成"), ("unlessAny", "完成数少于")):
        facts = action.get(key)
        if facts:
            if key in ("any", "unlessAny"):
                title += str(action.get("count" if key == "any" else "unlessCount", 1)) + "项"
            clauses.append(title + "：" + "、".join(titles.get(f, f) for f in facts))
    if action.get("price"):
        clauses.append(f"支付{action['price']}块奶酪")
    return "；".join(clauses)


def _action_rows(actions):
    titles = {"remedy": "获知醒酒办法", "frogYield": "蛙让出垫子", "feeOffered": "鼠哥开价",
              "catEnd": "结案后与黑猫交谈", **AUTO_SCENES}
    titles.update({a["id"]: a["label"] for a in actions if a["label"]})
    for action in actions:
        aid = action["id"]
        scene = titles.get(aid, aid)
        gate = _gates(action, titles)
        for field in FIELDS:
            values = action.get(field, [])
            for index, raw in enumerate([values] if isinstance(values, str) else values):
                if not raw:
                    continue
                condition = [gate] if gate else []
                if field in SPOKEN:
                    guard, speaker, body = _split(raw)
                    if speaker == "描述":
                        speaker = "旁白"
                    for flag in re.findall(r"\[([^\]]+)\]", guard):
                        state = "尚未完成：" if flag.startswith("!") else "已完成："
                        condition.append(state + titles.get(flag.lstrip("!"), flag.lstrip("!")))
                    if field == "wrong":
                        condition.append(f"选择第{index + 1}项")
                else:
                    speaker = {"question": "悲伤蛙", "answers": "芦笛", "label": "互动提示"}[field]
                    body = raw
                    if field == "answers":
                        condition.append("正确选项" if index == action["correct"] else "错误选项")
                yield dict(id=f"linear:{aid}:{field}:{index}", group="主线剧情", scene=scene,
                           kind=KINDS[field], speaker=speaker, zh=body, condition="；".join(condition))


def _capture(text, pattern, context):
    hits = list(re.finditer(pattern, text))
    if len(hits) != 1:
        raise ValueError(f"无法唯一定位 {context}（找到 {len(hits)} 处）")
    return hits[0]


def _ambient(sources):
    """Each item carries its original literal span, including quotes, for lossless C# edits."""
    text = sources[LINEAR]
    region = _capture(text, r"static string Idle\(string target\)\s*\{([\s\S]*?)\n\s*default:", "LinearCase.Idle")
    for branch in IDLE_CASE.finditer(region[1]):
        target = branch[1]
        index = 0
        for literal in re.finditer(STRING, branch[2]):
            raw = json.loads(literal.group())
            prefix, separator, body = raw.partition("　")
            if not separator:
                continue
            start = region.start(1) + branch.start(2) + literal.start()
            speaker = prefix or "张阿菊／黛西"
            condition = "无可用剧情互动"
            if target == "NPC_005":
                condition += "；" + DOG_IDLE[index]
            elif target == "NPC_010":
                condition += "；已找到黑猫"
            row = dict(id=f"ambient:{target}:{index}", group="角色闲聊", scene=speaker + "闲聊",
                       kind="闲聊", speaker=speaker, zh=body, condition=condition)
            yield row, LINEAR, start, start + len(literal.group()), prefix + separator
            index += 1
        if index == 0:
            raise ValueError("无法定位角色闲聊：" + target)

    # Anchor on the code that displays each line, so subsequent imports can edit it again.
    phrases = (
        (LINEAR, "frogRetry", rf'reason\s*\?\?\s*({STRING})', "池塘答问", "未配置专属答错回应"),
        (VIEW, "feeOffer", rf'GameLocale\.Speech\("鼠哥",\s*({STRING})', "保管费报价", "购买黑猫的消息前"),
        (VIEW, "mouseChicks", rf'a\.id=="mouseChicks"\)\)\s*hint\+=gap\+GameLocale\.Line\(({STRING})',
         "墙缝货单", "小鸡去向的消息仍可购买"),
        (VIEW, "mouseSound", rf'a\.id=="mouseSound"\)\)\s*hint\+=gap\+GameLocale\.Line\(({STRING})',
         "墙缝货单", "怪叫的消息仍可购买"),
    )
    for path, key, pattern, scene, condition in phrases:
        hit = _capture(sources[path], pattern, key)
        value = json.loads(hit[1])
        speaker, sep, body = value.partition("　") if key == "frogRetry" else ("鼠哥", "", value)
        if key in ("mouseChicks", "mouseSound"):
            speaker = "鼠兄弟（货单）"
        row = dict(id=f"ambient:{key}:0", group="角色闲聊" if key == "frogRetry" else "鼠兄弟商店",
                   scene=scene, kind="答错回应" if key == "frogRetry" else "报价",
                   speaker=speaker, zh=body, condition=condition)
        yield row, path, hit.start(1), hit.end(1), speaker + sep if sep else ""


def linear_rows(root: Path):
    actions = json.loads((root / CASE).read_bytes())["actions"]
    rows = list(_action_rows(actions))
    sources = {path: _read(root / path) for path in (LINEAR, VIEW)}
    rows.extend(row for row, *_ in _ambient(sources))
    return rows


def _replace_literals(text, edits):
    for start, end, value in sorted(edits, reverse=True):
        text = text[:start] + json.dumps(value, ensure_ascii=False) + text[end:]
    return text


def _replace_quotes(text, changes):
    # One pass: a replacement is never mistaken for another line's old value.
    if not changes:
        return text
    pattern = "|".join(re.escape(old) for old in sorted(changes, key=len, reverse=True) if old)
    return re.sub(pattern, lambda hit: changes[hit.group()], text)


def _stage_mirrors(root, action, speech, original, staged):
    """Refresh verbatim receipt lines, quoted notes, and testimony cards of this action."""
    edits = {}
    quote_edits = {}
    for field, index, old, new in speech:
        before = original[field][index]
        after = action[field][index]
        edits[before] = after
        quote_edits[old] = new
        if action["id"] == "paidFrog" and field == "lines" and index == 2:
            quote_edits[old.rstrip("。")] = new.rstrip("。")
            text = _read(root / BOOK)
            hit = _capture(text, rf'GameLocale\.Speech\("鼠哥",\s*({STRING})', "旧档中鼠哥的证词")
            if json.loads(hit[1]) != old:
                raise ValueError("旧档中鼠哥的证词与主线不一致")
            staged[root / BOOK] = _replace_literals(text, [(*hit.span(1), new)]).encode()
        if action["id"] == "frogWords" and field == "lines" and index == 3:
            # Both the filed testimony and the puzzle omit the spoken lead-in.
            quote_edits[old.removeprefix("然后……")] = new.removeprefix("然后……")
        if action["id"] == "mouseSound" and field == "lines" and index == 0 and "！" in old and "！" in new:
            quote_edits[old.partition("！")[0] + "！"] = new.partition("！")[0] + "！"

    for i, note in enumerate(original.get("notes", [])):
        if note in edits:
            action["notes"][i] = edits[note]
        else:
            action["notes"][i] = re.sub("“([^”]*)”", lambda hit: "“" + _replace_quotes(hit[1], quote_edits) + "”", note)

    puzzle = action.get("puzzle")
    if puzzle not in ("Q04", "Q05", "Q07", "Q13"):
        return
    path = root / CARDS
    text = staged[path].decode() if path in staged else _read(path)
    section = _capture(text, rf'static MiniGameContent {puzzle}\(\)([\s\S]*?return c;)', puzzle)
    replacements = []
    for hit in re.finditer(rf'\bK\("[^"]+",\s*({STRING})', section[1]):
        old = json.loads(hit[1])
        changes = dict(quote_edits)
        if puzzle == "Q07":
            for before, after in quote_edits.items():
                if "……" in before:
                    changes[before.replace("……", "")] = after.replace("……", "")
        new = _replace_quotes(old, changes)
        if old != new:
            replacements.append((section.start(1) + hit.start(1), section.start(1) + hit.end(1), new))
    if replacements:
        staged[path] = _replace_literals(text, replacements).encode()


def stage_linear(root: Path, updates):
    """Return changed files only, with no writes. Stale IDs and source text fail before import."""
    root = root.resolve()
    relevant = {k: v for k, v in updates.items() if k.startswith(("linear:", "ambient:"))}
    if not relevant:
        return {}
    staged = {}
    path = root / CASE
    source = _read(path)
    data = json.loads(source.lstrip("\ufeff"))
    sources = {p: _read(root / p) for p in (LINEAR, VIEW)}
    rows = {row["id"]: row for row in _action_rows(data["actions"])}
    ambient = {}
    for row, p, start, end, prefix in _ambient(sources):
        rows[row["id"]] = row
        ambient[row["id"]] = (p, start, end, prefix)
    for key, (old, new) in relevant.items():
        if key not in rows or rows[key]["zh"] != old:
            raise ValueError("台词来源已更改，请重新导出：" + key)
        if not new.strip() or new != new.strip():
            raise ValueError("台词为空或首尾有多余空白：" + key)

    literal_edits = {}
    for key, (p, start, end, prefix) in ambient.items():
        if key in relevant and relevant[key][0] != relevant[key][1]:
            literal_edits.setdefault(p, []).append((start, end, prefix + relevant[key][1]))
    for p, edits in literal_edits.items():
        staged[root / p] = _replace_literals(sources[p], edits).encode()

    changed = False
    for action in data["actions"]:
        original = {k: list(v) if isinstance(v, list) else v for k, v in action.items()}
        speech = []
        for key, (old, new) in relevant.items():
            if not key.startswith("linear:" + action["id"] + ":") or old == new:
                continue
            _, _, field, position = key.split(":")
            index = int(position)
            if field in SPOKEN:
                raw = action[field][index]
                action[field][index] = raw[:-len(old)] + new
                speech.append((field, index, old, new))
            elif isinstance(action[field], list):
                action[field][index] = new
            else:
                action[field] = new
            changed = True
        if speech:
            _stage_mirrors(root, action, speech, original, staged)
    if changed:
        result = json.dumps(data, indent=2, ensure_ascii=False)
        if source.startswith("\ufeff"):
            result = "\ufeff" + result
        if source.endswith("\n"):
            result += "\n"
        if "\r\n" in source:
            result = result.replace("\n", "\r\n")
        staged[path] = result.encode()
    return staged
