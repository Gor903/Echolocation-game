#!/usr/bin/env python3
"""Copies the downloadable levels for publishing (.github/workflows/publish.yml).

    publish_levels.py <cloud/levels> <target> yes|no

"no" leaves unreleased packs out: the online packs-test.json becomes a copy of packs.json,
and only level files that packs.json lists are copied. index.json, which builds from before
19 December 2026 read, goes online with no packs: those builds say there are no new levels. The project's
own cloud/levels keeps everything, for Unity and the tests.
"""
import json
import re
import shutil
import sys
from pathlib import Path


def levels_in(path):
    text = re.sub(r"^\s*//.*$", "", path.read_text(encoding="utf-8"), flags=re.M)
    return [level for pack in json.loads(text)["packs"] for level in pack["levels"]]


def main(source, target, test_packs):
    if test_packs not in ("yes", "no"):
        sys.exit(f"test packs must be yes or no, not {test_packs!r}")
    source, target = Path(source), Path(target)
    lists = {"packs.json": "packs.json",
             "packs-test.json": "packs-test.json" if test_packs == "yes" else "packs.json"}
    target.mkdir(parents=True)
    (target / "index.json").write_text('{ "format": 1, "packs": [] }\n', encoding="utf-8")
    levels = set()
    for name, copy_of in lists.items():
        shutil.copy(source / copy_of, target / name)
        levels.update(levels_in(source / copy_of))
    for level in levels:
        shutil.copy(source / f"{level}.json", target)
    print(f"{len(levels)} level files published, test packs: {test_packs}")


if __name__ == "__main__":
    main(*sys.argv[1:])
