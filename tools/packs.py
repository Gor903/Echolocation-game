#!/usr/bin/env python3
"""Sets what players see of the level packs, in cloud/levels/packs.json.

    packs.py show
    packs.py date 41-80 2027-01-14    upload date: phones say "Coming 14 Jan"; no levels online
    packs.py pack 41-80               upload pack: its levels too; the game opens them on that day

Only edits the file; publish.yml puts it online. The button for it is the `level packs`
workflow (docs/LEVELS.md, Test mode).
"""
import datetime
import json
import re
import sys
from pathlib import Path

FILE = Path(__file__).resolve().parent.parent / "cloud/levels/packs.json"


def parse(text):
    return json.loads(re.sub(r"^\s*//.*$", "", text, flags=re.M))["packs"]


def day_online(pack):
    """The release day phones know, or None."""
    return pack.get("announced") if pack.get("online") is False else pack.get("release")


def set_fields(text, pack_id, **fields):
    """Changes the pack's own lines and leaves the comments; None takes a line out."""
    start = text.index("\n", text.index(f'"id": "{pack_id}"')) + 1
    end = text.index('      "levels": [', start)
    lines = text[start:end].splitlines(keepends=True)
    for name, value in fields.items():
        lines = [line for line in lines if not line.strip().startswith(f'"{name}":')]
        if value is not None:
            lines.append(f'      "{name}": {json.dumps(value)},\n')
    return text[:start] + "".join(lines) + text[end:]


def upload_date(text, packs, pack, day):
    try:
        date = datetime.date.fromisoformat(day)
    except ValueError:
        sys.exit(f"The date must look like 2027-01-14, not {day!r}.")
    if date <= today():
        sys.exit(f"{day} is not in the future.")
    old = day_online(pack)
    if old and old <= today().isoformat():
        sys.exit(f"{pack['id']} is out since {old}: its date can't move any more.")
    i = packs.index(pack)
    if i > 0 and not (day_online(packs[i - 1]) or "9999") < day:
        sys.exit(f"{packs[i - 1]['id']} must have an earlier date first.")
    if i + 1 < len(packs) and (day_online(packs[i + 1]) or "9999") <= day:
        sys.exit(f"{packs[i + 1]['id']} comes out before that.")
    product = pack.get("product") or pack["id"].replace("-", "_")
    if pack.get("online") is False or not pack["levels"]:
        return set_fields(text, pack["id"], online=False, product=product, announced=date.isoformat())
    return set_fields(text, pack["id"], release=date.isoformat())


def upload_pack(text, packs, pack):
    if not pack["levels"]:
        sys.exit(f"{pack['id']} has no levels yet.")
    if pack.get("online") is not False:
        sys.exit(f"{pack['id']} is online already.")
    if not pack.get("announced"):
        sys.exit(f"{pack['id']} has no date yet: upload the date first.")
    day = max(pack["announced"], today().isoformat())
    return set_fields(text, pack["id"], online=None, announced=None, release=day)


def today():
    return datetime.datetime.now(datetime.timezone.utc).date()


def show(packs):
    for pack in packs:
        day = day_online(pack)
        levels = pack["levels"] and pack.get("online") is not False
        print(f"{pack['id']}: {'date ' + day if day else 'no date (Coming soon)'}, "
              f"levels {'online' if levels else 'not online' if pack['levels'] else 'not made yet'}")


def main(action="show", name="", day=""):
    text = FILE.read_text(encoding="utf-8")
    packs = parse(text)
    if action != "show":
        pack = next((p for p in packs if p["id"] == f"pack-{name}"), None)
        if pack is None:
            sys.exit(f"There is no pack {name!r}.")
        if action == "date":
            text = upload_date(text, packs, pack, day)
        elif action == "pack":
            text = upload_pack(text, packs, pack)
        else:
            sys.exit(__doc__)
        packs = parse(text)
        FILE.write_text(text, encoding="utf-8")
    show(packs)


if __name__ == "__main__":
    main(*sys.argv[1:])
