#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors.
# Licensed under the Apache License, Version 2.0.
"""Compare a fresh baseline run with the committed docs/validation/baseline-results.csv.

Fails (exit code 1) on regressions: an entry that is valid in the committed file is not valid any more,
or an entry disappeared. Improvements are reported; they mean the committed CSV should be updated in the
same PR (copy results.csv over docs/validation/baseline-results.csv).

Usage: compare_baseline.py <committed.csv> <fresh.csv> [--summary <markdown file>]
"""

import argparse
import csv
import sys


def load(path):
    with open(path, encoding="utf-8", newline="") as f:
        return {(r["set"], r["group"], r["input"]): r for r in csv.DictReader(f)}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("committed")
    ap.add_argument("fresh")
    ap.add_argument("--summary", help="append a Markdown summary to this file (e.g. $GITHUB_STEP_SUMMARY)")
    a = ap.parse_args()

    old, new = load(a.committed), load(a.fresh)
    regressions, improvements, other = [], [], []

    for key, o in sorted(old.items()):
        n = new.get(key)
        if n is None:
            regressions.append((key, o["status"], "missing", o["errors"], ""))
        elif o["status"] == "valid" and n["status"] != "valid":
            regressions.append((key, o["status"], n["status"], o["errors"], n["errors"]))
        elif o["status"] != "valid" and n["status"] == "valid":
            improvements.append((key, o["status"], n["status"], o["errors"], n["errors"]))
        elif o["status"] != n["status"] or o["errors"] != n["errors"]:
            other.append((key, o["status"], n["status"], o["errors"], n["errors"]))
    added = [(key, "-", n["status"], "", n["errors"]) for key, n in sorted(new.items()) if key not in old]

    def table(title, rows):
        if not rows:
            return []
        lines = [f"### {title} ({len(rows)})", "", "| Set | Group | Input | Before | After | Errors before | Errors after |",
                 "|---|---|---|---|---|---|---|"]
        for (s, g, i), before, after, eb, ea in rows:
            lines.append(f"| {s} | {g} | `{i}` | {before} | {after} | {eb} | {ea} |")
        return lines + [""]

    def count_valid(rows):
        return sum(1 for r in rows.values() if r["status"] == "valid")

    report = [f"## Validation roundtrip: {count_valid(new)} of {len(new)} valid "
              f"(committed baseline: {count_valid(old)} of {len(old)})", ""]
    report += table("Regressions", regressions)
    report += table("Improvements - update docs/validation/baseline-results.csv", improvements)
    report += table("Changed error IDs", other)
    report += table("New entries", added)
    if not (regressions or improvements or other or added):
        report.append("No changes against the committed baseline.")
    text = "\n".join(report) + "\n"

    print(text)
    if a.summary:
        with open(a.summary, "a", encoding="utf-8") as f:
            f.write(text)

    if regressions:
        print(f"::error::{len(regressions)} regression(s) against docs/validation/baseline-results.csv")
        return 1
    if improvements or other or added:
        print("::warning::Results differ from docs/validation/baseline-results.csv; update the file in this PR.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
