#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors.
# Licensed under the Apache License, Version 2.0.
"""Compare a fresh baseline run with the committed docs/validation/baseline-results.csv.

Fails (exit code 1) on regressions: an entry that is valid in the committed file is not valid any more,
an entry disappeared, or a roundtrip loses more data (column "lost": leaf elements/attributes of the
original that are missing after the roundtrip). Improvements are reported; they mean the committed CSV should be updated in the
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

    more_lost, less_lost = [], []
    for key, o in sorted(old.items()):
        n = new.get(key)
        if n is None or not o.get("lost") or not n.get("lost"):
            continue  # column missing in older files, or not an XML roundtrip
        if int(n["lost"]) > int(o["lost"]):
            more_lost.append((key, o["lost"], n["lost"], "", ""))
        elif int(n["lost"]) < int(o["lost"]):
            less_lost.append((key, o["lost"], n["lost"], "", ""))
    if any(n.get("lost") for n in new.values()) and not any(o.get("lost") for o in old.values()):
        other.append((("-", "-", "column 'lost' added"), "", "", "", ""))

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
    report += table("Regressions: more data lost on roundtrip (Before/After = lost leaf paths)", more_lost)
    report += table("Less data lost on roundtrip - update docs/validation/baseline-results.csv", less_lost)
    if not (regressions or improvements or other or added or more_lost or less_lost):
        report.append("No changes against the committed baseline.")
    text = "\n".join(report) + "\n"

    print(text)
    if a.summary:
        with open(a.summary, "a", encoding="utf-8") as f:
            f.write(text)

    if regressions or more_lost:
        print(f"::error::{len(regressions) + len(more_lost)} regression(s) against docs/validation/baseline-results.csv")
        return 1
    if improvements or other or added or less_lost:
        print("::warning::Results differ from docs/validation/baseline-results.csv; update the file in this PR.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
