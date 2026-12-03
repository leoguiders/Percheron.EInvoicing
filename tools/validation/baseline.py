#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors.
# Licensed under the Apache License, Version 2.0.
"""Validation baseline for Percheron.EInvoicing.

Validates official sample files and the library's own output with the
official validators and writes a machine-readable result file plus a
Markdown summary.

Sets:
  original   official samples as published (checks the validators/corpus)
  roundtrip  each sample loaded with the library and written again (v2.3)
  generate   the unit-test invoice written for every version/profile/format

Validators:
  KoSIT validator + XRechnung configuration  -> UBL and XRechnung CII
  Mustang                                    -> other CII (ZUGFeRD/Factur-X) and PDF

Usage:
  baseline.py --repo <repo> --tools <dir with validator.jar, xr/, mustang.jar>
              --testsuite <xrechnung-testsuite checkout> --out <dir>
"""

import argparse
import collections
import csv
import glob
import json
import os
import re
import subprocess
import sys
import xml.etree.ElementTree as ET

UBL_NS = "urn:oasis:names:specification:ubl:schema:xsd:"
SVRL = "{http://purl.oclc.org/dsdl/svrl}"
REP = "{http://www.xoev.de/de/validator/varl/1}"


def corpus(repo, testsuite, include_local=False):
    """Return a list of (group, path) for the official samples.

    include_local adds the samples of info packages that are not committed (ZUGFeRD 2.5.2: only the schemas
    may be redistributed). Such results must not go into the committed baseline-results.csv."""
    items = []

    def add(group, pattern):
        for p in sorted(glob.glob(pattern, recursive=True)):
            items.append((group, p))

    doc = os.path.join(repo, "documentation")
    add("zugferd-2.4", os.path.join(doc, "zugferd240de", "Beispiele", "**", "*.xml"))
    add("zugferd-2.4-pdf", os.path.join(doc, "zugferd240de", "Beispiele", "**", "*_fx.pdf"))
    add("zugferd-2.3.3", os.path.join(doc, "zugferd233de", "Beispiele", "**", "*.xml"))
    add("xrechnung-testsuite", os.path.join(testsuite, "src", "test", "**", "*.xml"))
    add("demodata", os.path.join(repo, "demodata", "**", "*.xml"))
    if include_local:
        add("zugferd-2.5.2", os.path.join(doc, "zugferd252de", "Beispiele", "**", "*.xml"))
        add("zugferd-2.5.2-pdf", os.path.join(doc, "zugferd252de", "Beispiele", "**", "*_fx.pdf"))
    return items


def route(path):
    """Pick the validator for a file."""
    if path.lower().endswith(".pdf"):
        return "mustang"
    with open(path, "rb") as f:
        head = f.read(200_000).decode("utf-8", "replace")
    if UBL_NS in head:
        return "kosit"
    m = re.search(r"GuidelineSpecifiedDocumentContextParameter>\s*<[^>]*ID[^>]*>([^<]+)<", head)
    if m and "xrechnung" in m.group(1).lower():
        return "kosit"
    return "mustang"


def run_library(repo, out, samples, source_pdf):
    tool = os.path.join(repo, "tools", "Percheron.EInvoicing.Baseline")
    subprocess.run(["dotnet", "build", tool, "-c", "Release", "-v", "q", "-nologo"], check=True,
                   stdout=subprocess.DEVNULL)
    results = []
    lst = os.path.join(out, "roundtrip-inputs.txt")
    with open(lst, "w", encoding="utf-8") as f:
        f.write("\n".join(p for _, p in samples))
    group_of = {p: g for g, p in samples}
    for mode, extra in (("roundtrip", [lst, os.path.join(out, "roundtrip")]),
                        ("generate", [os.path.join(out, "generate"), source_pdf])):
        proc = subprocess.run(["dotnet", "run", "--project", tool, "-c", "Release", "--no-build", "--", mode, *extra],
                              check=True, capture_output=True, text=True)
        for line in proc.stdout.splitlines():
            d = json.loads(line)
            d["group"] = group_of.get(d.get("input"), "generated")
            results.append(d)
    return results


def run_kosit(tools, files, out):
    if not files:
        return {}
    rep_dir = os.path.join(out, "kosit-reports")
    os.makedirs(rep_dir, exist_ok=True)
    # Report names derive from the file name; copy inputs under unique names first.
    in_dir = os.path.join(out, "kosit-inputs")
    os.makedirs(in_dir, exist_ok=True)
    copies = {}
    for i, f in enumerate(files, 1):
        dst = os.path.join(in_dir, f"{i:04d}.xml")
        with open(f, "rb") as s, open(dst, "wb") as d:
            d.write(s.read())
        copies[f] = dst
    reports = {}
    for start in range(0, len(files), 200):
        chunk = files[start:start + 200]
        subprocess.run(["java", "-jar", os.path.join(tools, "validator.jar"),
                        "-s", os.path.join(tools, "xr", "scenarios.xml"), "-r", os.path.join(tools, "xr"),
                        "-o", rep_dir, *[copies[f] for f in chunk]], capture_output=True, text=True)
        for f in chunk:
            name = os.path.splitext(os.path.basename(copies[f]))[0] + "-report.xml"
            reports[f] = parse_kosit(os.path.join(rep_dir, name))
    return reports


def parse_kosit(report):
    if not os.path.exists(report):
        return {"status": "no-report", "messages": []}
    root = ET.parse(report).getroot()
    msgs = []
    for step in root.iter(REP + "validationStepResult"):
        for m in step.findall(REP + "message"):
            level = m.get("level", "error")
            if level not in ("error", "fatal", "warning"):
                continue
            text = "".join(m.itertext()).strip()
            rid = "XSD" if step.get("id") == "val-xsd" else (m.get("code") or rule_id(text))
            msgs.append({"id": rid, "severity": "warning" if level == "warning" else "error", "text": text[:300]})
    if root.find(REP + "noScenarioMatched") is not None:
        return {"status": "no-scenario", "messages": msgs}
    # The scenario's acceptMatch decides; the assessment records it.
    rejected = root.find(f"{REP}assessment/{REP}reject") is not None
    return {"status": "invalid" if rejected else "valid", "messages": msgs}


def run_mustang(tools, repo, files, out):
    if not files:
        return {}
    rep_dir = os.path.join(out, "mustang-reports")
    lst = os.path.join(out, "mustang-inputs.txt")
    with open(lst, "w", encoding="utf-8") as f:
        f.write("\n".join(files))
    proc = subprocess.run(["java", "-cp", os.path.join(tools, "mustang.jar"),
                           os.path.join(repo, "tools", "validation", "MustangBatch.java"), lst, rep_dir],
                          capture_output=True, text=True, cwd=out)
    reports = {}
    for line in proc.stdout.splitlines():
        if "\t" in line:
            rid, path = line.split("\t", 1)
            reports[path] = parse_mustang(os.path.join(rep_dir, rid + ".xml"))
    return reports


def rule_id(text):
    m = re.search(r"\[ID ([^\]]+)\]", text) or re.search(r"\[([A-Z]{2,}[-A-Z0-9]*-\d+[a-z]?)\]", text)
    if m:
        return m.group(1).strip()
    if "schema validation fails" in text or "cvc-" in text:
        return "XSD"
    return "OTHER"


def parse_mustang(report):
    try:
        root = ET.parse(report).getroot()
    except ET.ParseError as e:
        return {"status": "no-report", "messages": [{"id": "PARSE", "severity": "error", "text": str(e)}]}
    exc = root.find("exception")
    if exc is not None:
        return {"status": "exception", "messages": [{"id": "EXCEPTION", "severity": "error", "text": exc.text}]}
    msgs = []
    for section in root:
        if section.tag not in ("xml", "pdf", "messages"):
            continue
        for m in section.iter():
            if m.tag in ("error", "warning"):
                text = "".join(m.itertext()).strip()
                rid = rule_id(text)
                if section.tag == "pdf" and rid in ("OTHER",):
                    rid = "PDF/A"
                msgs.append({"id": rid, "severity": m.tag, "section": section.tag, "text": text[:300]})
    summaries = [s.get("status") for s in root.iter("summary")]
    status = summaries[-1] if summaries else "unknown"
    return {"status": status, "messages": msgs}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--repo", required=True)
    ap.add_argument("--tools", required=True)
    ap.add_argument("--testsuite", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--include-local", action="store_true",
                    help="also run the samples of local, uncommitted info packages (not for baseline-results.csv)")
    a = ap.parse_args()
    # absolute paths everywhere, so results do not depend on the working directory
    a.repo, a.tools, a.testsuite = (os.path.abspath(x) for x in (a.repo, a.tools, a.testsuite))
    out = os.path.abspath(a.out)
    os.makedirs(out, exist_ok=True)

    samples = corpus(a.repo, a.testsuite, a.include_local)
    lib = run_library(a.repo, out, samples, os.path.join(a.repo, "Percheron.EInvoicing.Pdf.Test", "dummy.pdf"))

    entries = [{"set": "original", "group": g, "input": p, "file": p} for g, p in samples]
    for d in lib:
        e = {"set": d["kind"].split("-")[0], "group": d["group"], "input": d.get("input"),
             "file": d.get("output"), "profile": d.get("profile"), "format": d.get("format"),
             "version": d.get("version")}
        if d["kind"] == "generate-pdf":
            e["group"] = "generated-pdf"
        if not d["ok"]:
            e.update(status="library-error", messages=[{"id": "LIBRARY", "severity": "error", "text": d["error"]}],
                     name=d.get("name"))
        entries.append(e)

    todo = [e for e in entries if "status" not in e]
    for e in todo:
        e["validator"] = route(e["file"])
    kosit = run_kosit(a.tools, [e["file"] for e in todo if e["validator"] == "kosit"], out)
    mustang = run_mustang(a.tools, a.repo, [e["file"] for e in todo if e["validator"] == "mustang"], out)
    for e in todo:
        e.update((kosit if e["validator"] == "kosit" else mustang).get(e["file"], {"status": "missing", "messages": []}))

    with open(os.path.join(out, "results.json"), "w", encoding="utf-8") as f:
        json.dump(entries, f, indent=1, ensure_ascii=False)

    # Compact, diff-friendly result list (paths relative to the repo / test suite).
    def rel(path):
        if not path:
            return ""
        for base, prefix in ((a.testsuite, "xrechnung-testsuite/"), (a.repo, ""), (out, "")):
            base = os.path.abspath(base) + os.sep
            if path.startswith(base):
                return prefix + path[len(base):]
        return path

    with open(os.path.join(out, "results.csv"), "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, lineterminator="\n")
        w.writerow(["set", "group", "input", "version", "profile", "format", "validator", "status", "errors"])
        for e in sorted(entries, key=lambda e: (e["set"], e["group"], rel(e.get("input") or e.get("file") or e.get("name")))):
            errors = sorted({m["id"] for m in e.get("messages", []) if m["severity"] == "error"})
            w.writerow([e["set"], e["group"], rel(e.get("input") or e.get("file")) or e.get("name"), e.get("version") or "",
                        e.get("profile") or "", e.get("format") or "", e.get("validator", ""), e["status"], " ".join(errors)])

    # Short console summary; the report is written separately.
    c = collections.Counter((e["set"], e["group"], e["status"]) for e in entries)
    for k in sorted(c):
        print(*k, c[k], sep="\t")


if __name__ == "__main__":
    sys.exit(main())
