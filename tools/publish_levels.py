#!/usr/bin/env python3
"""Copies the downloadable levels for publishing (.github/workflows/publish.yml).

    publish_levels.py <cloud/levels> <target>

Copies packs.json and the level files it lists. A pack with "online": false stays in this
project, for Unity and the tests: online it has no levels, so phones say "Coming soon", or
"Coming 14 Jan" once it also has "announced": "2027-01-14". For older games: packs-test.json (test mode up to version 13) is a copy of
the same list, and index.json (before 19 December 2026) has no packs.
"""
import json
import re
import shutil
import sys
from pathlib import Path


def public(pack):
    """The pack as phones get it."""
    announced = pack.pop("announced", None)
    if pack.pop("online", True):
        if announced:
            sys.exit(f'{pack["id"]}: "announced" is only for "online": false; set "release"')
        return pack
    shown = {"id": pack["id"], "size": pack["size"], "levels": []}
    if announced:
        shown.update(release=announced, product=pack["product"])
    return shown


def main(source, target):
    source, target = Path(source), Path(target)
    text = re.sub(r"^\s*//.*$", "", (source / "packs.json").read_text(encoding="utf-8"), flags=re.M)
    index = json.loads(text)
    index["packs"] = [public(pack) for pack in index["packs"]]
    target.mkdir(parents=True)
    for name in ("packs.json", "packs-test.json"):
        (target / name).write_text(json.dumps(index, indent=2) + "\n", encoding="utf-8")
    (target / "index.json").write_text('{ "format": 1, "packs": [] }\n', encoding="utf-8")
    levels = [level for pack in index["packs"] for level in pack["levels"]]
    for level in levels:
        shutil.copy(source / f"{level}.json", target)
    print(f"{len(levels)} level files published")


if __name__ == "__main__":
    main(*sys.argv[1:])
