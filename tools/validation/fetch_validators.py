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
import time
import urllib.error
import urllib.request
import zipfile

ATTEMPTS = 5


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def download(url, dest):
    """Download with retries: GitHub release assets redirect to short-lived signed URLs that occasionally
    fail (e.g. HTTP 618 "jwt:expired") or time out; a new attempt gets a fresh URL."""
    for attempt in range(1, ATTEMPTS + 1):
        try:
            request = urllib.request.Request(url, headers={"User-Agent": "Percheron.EInvoicing-validation"})
            with urllib.request.urlopen(request, timeout=120) as response, open(dest, "wb") as f:
                while True:
                    block = response.read(1 << 20)
                    if not block:
                        break
                    f.write(block)
            return
        except (urllib.error.URLError, TimeoutError, ConnectionError) as e:
            if os.path.exists(dest):
                os.remove(dest)
            if attempt == ATTEMPTS or getattr(e, "code", None) == 404:
                raise
            wait = 5 * attempt
            print(f"download failed ({e}), attempt {attempt}/{ATTEMPTS}, retrying in {wait}s", file=sys.stderr)
            time.sleep(wait)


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
                for attempt in range(1, ATTEMPTS + 1):
                    if subprocess.run(["git", "-c", "advice.detachedHead=false", "clone", "-q", "--depth", "1", "-b", pin["version"], pin["git"], dest]).returncode == 0:
                        break
                    if attempt == ATTEMPTS:
                        sys.exit(f"{name}: git clone failed")
                    time.sleep(5 * attempt)
            print(f"{name} {pin['version']}: {dest}")
            continue
        dest = os.path.join(target, pin["file"])
        if not os.path.exists(dest) or sha256(dest) != pin["sha256"]:
            download(pin["url"], dest)
        actual = sha256(dest)
        if actual != pin["sha256"]:
            sys.exit(f"{name}: checksum mismatch ({actual})")
        if "unzip_to" in pin:
            with zipfile.ZipFile(dest) as z:
                z.extractall(os.path.join(target, pin["unzip_to"]))
        print(f"{name} {pin['version']}: ok")


if __name__ == "__main__":
    main()
