#!/usr/bin/env python3
"""Copies the downloadable levels for publishing (.github/workflows/publish.yml).

    publish_levels.py <cloud/levels> <target>

Copies packs.json, index.json (old builds) and the level files they list. Version 13 and
older read packs-test.json in test mode, so it is published as a copy of packs.json.
"""
import json
import re
import shutil
import sys
from pathlib import Path


def levels_in(path):
    text = re.sub(r"^\s*//.*$", "", path.read_text(encoding="utf-8"), flags=re.M)
    return [level for pack in json.loads(text)["packs"] for level in pack["levels"]]


def main(source, target):
    source, target = Path(source), Path(target)
    target.mkdir(parents=True)
    levels = set()
    for name in ("index.json", "packs.json"):
        shutil.copy(source / name, target / name)
        levels.update(levels_in(source / name))
    shutil.copy(source / "packs.json", target / "packs-test.json")
    for level in levels:
        shutil.copy(source / f"{level}.json", target)
    print(f"{len(levels)} level files published")


if __name__ == "__main__":
    main(*sys.argv[1:])
