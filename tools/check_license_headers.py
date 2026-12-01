#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors
# Licensed under the Apache License, Version 2.0 (the "License"); see LICENSE.txt.
"""Checks that every tracked file matching a pattern in .licenserc.json carries the license text in its header.

Replaces the Docker based kt3k/license_checker action: no network, no container, standard library only.
.licenserc.json maps glob patterns to the required text, e.g. {"**/*.cs": "Apache License, Version 2.0"}.
The text has to appear within the first HEADER_LINES lines of the file.
"""
import fnmatch
import json
import os
import subprocess
import sys

HEADER_LINES = 30


def tracked_files(repo):
    out = subprocess.run(["git", "-C", repo, "ls-files", "-z"], check=True, capture_output=True).stdout
    return [f for f in out.decode("utf-8").split("\0") if f]


def matches(path, pattern):
    # "**/*.cs" should also match files in the repository root
    return fnmatch.fnmatch(path, pattern) or (pattern.startswith("**/") and fnmatch.fnmatch(path, pattern[3:]))


def main():
    repo = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
    rules = json.load(open(os.path.join(repo, ".licenserc.json"), encoding="utf-8"))
    files = tracked_files(repo)
    checked = 0
    missing = []
    for pattern, text in rules.items():
        for path in files:
            if not matches(path, pattern):
                continue
            checked += 1
            with open(os.path.join(repo, path), encoding="utf-8-sig", errors="replace") as f:
                head = "".join(line for _, line in zip(range(HEADER_LINES), f))
            if text not in head:
                missing.append((path, text))
    for path, text in missing:
        print("::error file=%s::license header missing ('%s' not in the first %d lines)" % (path, text, HEADER_LINES))
    print("%d files checked, %d without license header" % (checked, len(missing)))
    sys.exit(1 if missing else 0)


if __name__ == "__main__":
    main()
