#!/usr/bin/env python3
"""Sets what players see of the level packs, in cloud/levels.

    packs.py show
    packs.py date 41-80 2027-01-14    upload date: phones say "Coming 14 Jan"
    packs.py pack 41-80               upload pack: its levels too; the game opens them on that day

Only edits release-dates.json (the day) and packs.json ("online"); publish.yml puts them
online. The button for it is the `level packs` workflow (docs/LEVELS.md, Putting a pack online).
"""
import datetime
import re
import sys
from pathlib import Path

from publish_levels import is_day, label, load

FOLDER = Path(__file__).resolve().parent.parent / "cloud/levels"


def set_day(name, day):
    """Changes the pack's own line and leaves the comments."""
    file = FOLDER / "release-dates.json"
    text, changed = re.subn(rf'^(\s*"{re.escape(name)}": )"[^"]*"', rf'\g<1>"{day}"', file.read_text(encoding="utf-8"), flags=re.M)
    if changed != 1:
        sys.exit(f"{file.name} has no line of its own for {name}.")
    file.write_text(text, encoding="utf-8")


def set_online(name):
    """Takes the pack's "online": false out of packs.json."""
    file = FOLDER / "packs.json"
    text = file.read_text(encoding="utf-8")
    start = text.index(f'"id": "pack-{name}"')
    end = text.index('"levels": [', start)
    entry = re.sub(r'\n\s*"online": false,', "", text[start:end])
    file.write_text(text[:start] + entry + text[end:], encoding="utf-8")


def upload_date(name, days, day):
    if not is_day(day):
        sys.exit(f"The date must look like 2027-01-14, not {day!r}.")
    if day <= today():
        sys.exit(f"{day} is not in the future.")
    if days[name] and days[name] <= today():
        sys.exit(f"{name} is out since {days[name]}: its date can't move any more.")
    names = list(days)
    i = names.index(name)
    if i > 0 and not (days[names[i - 1]] or "9999") < day:
        sys.exit(f"{names[i - 1]} must have an earlier date first.")
    if i + 1 < len(names) and (days[names[i + 1]] or "9999") <= day:
        sys.exit(f"{names[i + 1]} comes out before that.")
    set_day(name, day)


def upload_pack(name, days, pack):
    if not pack["levels"]:
        sys.exit(f"{name} has no levels yet.")
    if not days[name]:
        sys.exit(f"{name} has no date yet: upload the date first.")
    if pack.get("online") is not False:
        sys.exit(f"{name} is online already.")
    if days[name] < today():
        set_day(name, today())
    set_online(name)


def today():
    return datetime.datetime.now(datetime.timezone.utc).date().isoformat()


def show():
    index, days = load(FOLDER)
    for pack in index["packs"]:
        day = days[label(pack)]
        online = day and pack.get("online") is not False
        print(f"{label(pack)}: {'date ' + day if day else 'no date (Coming soon)'}, "
              f"levels {'not made yet' if not pack['levels'] else 'online' if online else 'not online'}")


def main(action="show", name="", day=""):
    if action != "show":
        index, days = load(FOLDER)
        pack = next((p for p in index["packs"] if label(p) == name), None)
        if pack is None:
            sys.exit(f"There is no pack {name!r}.")
        if action == "date":
            upload_date(name, days, day)
        elif action == "pack":
            upload_pack(name, days, pack)
        else:
            sys.exit(__doc__)
    show()


if __name__ == "__main__":
    main(*sys.argv[1:])
