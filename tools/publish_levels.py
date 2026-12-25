#!/usr/bin/env python3
"""Copies the downloadable levels for publishing (.github/workflows/publish.yml).

    publish_levels.py <cloud/levels> <target>

Copies release-dates.json, messages.json, packs.json and the level files it lists. A pack with
"online": false, or with no day yet, goes online without its levels.
The published packs.json also gets each day as "release": games up to version 14 read it
there. Newer ones read release-dates.json only.
"""
import datetime
import json
import re
import shutil
import sys
from pathlib import Path


def parse(text):
    return json.loads(re.sub(r"^\s*//.*$", "", text, flags=re.M))


def label(pack):
    """ "41-80", as release-dates.json calls the pack."""
    return pack["id"].removeprefix("pack-")


def load(folder):
    """packs.json, and the day of each pack ("2027-02-01", or None for "soon"), checked."""
    index = parse((Path(folder) / "packs.json").read_text(encoding="utf-8"))
    lines = parse((Path(folder) / "release-dates.json").read_text(encoding="utf-8"))["dates"]
    names = [label(pack) for pack in index["packs"]]
    if list(lines) != names:
        sys.exit(f"release-dates.json must have one line for each pack in packs.json, in the same order: {', '.join(names)}")
    days, before = {}, ""
    for name, day in lines.items():
        if day != "soon" and not is_day(day):
            sys.exit(f'{name}: the date must look like "2027-02-01", or be "soon", not {day!r}.')
        if day != "soon" and day <= before:
            sys.exit(f"{name} must come out after the pack before it.")
        days[name] = None if day == "soon" else day
        before = "9999" if day == "soon" else day
    return index, days


def is_day(text):
    try:
        return datetime.date.fromisoformat(text).isoformat() == text
    except (TypeError, ValueError):
        return False


def messages(folder):
    """messages.json, checked: the game ignores the whole file if one message is wrong."""
    content = parse((Path(folder) / "messages.json").read_text(encoding="utf-8"))
    numbers = {"everyDays": (1, 365), "hour": (0, 23), "olderThan": (1, 2**31 - 1)}
    for message in content["messages"]:
        text = message.get("text")
        if not isinstance(text, str) or not text.strip():
            sys.exit(f"A message has no text: {message}")
        first = message.get("first")
        last = message.get("last", first)
        if not is_day(first) or not is_day(last) or last < first:
            sys.exit(f'{text!r}: "first" and "last" must be days like "2027-02-01", in order.')
        for name, value in message.items():
            if name in ("text", "first", "last"):
                continue
            if name not in numbers:
                sys.exit(f"{text!r}: unknown setting {name!r}.")
            least, most = numbers[name]
            if type(value) is not int or not least <= value <= most:
                sys.exit(f"{text!r}: {name} must be a whole number from {least} to {most}.")
    return content


def public(pack, day):
    """The pack as phones get it."""
    online = pack.pop("online", True)
    if day is None:
        return {"id": pack["id"], "size": pack["size"], "levels": []}
    levels = pack.pop("levels")
    return {**pack, "release": day, "levels": levels if online else []}


def main(source, target):
    source, target = Path(source), Path(target)
    index, days = load(source)
    index["packs"] = [public(pack, days[label(pack)]) for pack in index["packs"]]
    dates = {"format": 1, "dates": {name: day or "soon" for name, day in days.items()}}
    texts = messages(source)
    target.mkdir(parents=True)
    for name, content in (("packs.json", index), ("release-dates.json", dates), ("messages.json", texts)):
        (target / name).write_text(json.dumps(content, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    levels = [level for pack in index["packs"] for level in pack["levels"]]
    for level in levels:
        shutil.copy(source / f"{level}.json", target)
    print(f"{len(levels)} level files published")


if __name__ == "__main__":
    main(*sys.argv[1:])
