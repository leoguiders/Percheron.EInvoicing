#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors.
# Licensed under the Apache License, Version 2.0.
"""Download the pinned validators (validators.json) into a tools directory and verify their checksums.

Usage: fetch_validators.py <target-dir>
"""

import hashlib
import json
import os
import subprocess
import sys
import urllib.request
import zipfile


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def main():
    target = os.path.abspath(sys.argv[1])
    os.makedirs(target, exist_ok=True)
    with open(os.path.join(os.path.dirname(__file__), "validators.json"), encoding="utf-8") as f:
        pins = json.load(f)

    for name, pin in pins.items():
        if name.startswith("_"):
            continue
        if "git" in pin:
            dest = os.path.join(target, pin["dir"])
            if not os.path.isdir(dest):
                subprocess.run(["git", "-c", "advice.detachedHead=false", "clone", "-q", "--depth", "1", "-b", pin["version"], pin["git"], dest], check=True)
            print(f"{name} {pin['version']}: {dest}")
            continue
        dest = os.path.join(target, pin["file"])
        if not os.path.exists(dest) or sha256(dest) != pin["sha256"]:
            urllib.request.urlretrieve(pin["url"], dest)
        actual = sha256(dest)
        if actual != pin["sha256"]:
            sys.exit(f"{name}: checksum mismatch ({actual})")
        if "unzip_to" in pin:
            with zipfile.ZipFile(dest) as z:
                z.extractall(os.path.join(target, pin["unzip_to"]))
        print(f"{name} {pin['version']}: ok")


if __name__ == "__main__":
    main()
