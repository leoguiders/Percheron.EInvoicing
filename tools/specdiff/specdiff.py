#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors
# Licensed under the Apache License, Version 2.0 (the "License"); see LICENSE.txt.
"""Compares two Factur-X/ZUGFeRD schema folders (phase 4: "spec diff per script").

    python3 tools/specdiff/specdiff.py documentation/zugferd240de/Schema documentation/zugferd252de/Schema \
        [--codelists OLD.xlsx NEW.xlsx] > report.md

Per profile (folders 0_..4_ are matched by their leading digit):
  - XSD: elements per complex type (added/removed, changed type or cardinality), enumerations of the qualified data types
  - Schematron: asserts by id (added/removed, changed test or message)
  - codedb.xml: code lists by id (codes added/removed)
Optionally the EN 16931 code list workbooks (codes added/removed per sheet).
Standard library only.
"""
import argparse
import glob
import os
import re
import sys
import xml.etree.ElementTree as ET

XS = "{http://www.w3.org/2001/XMLSchema}"
SCH = "{http://purl.oclc.org/dsdl/schematron}"
PROFILES = {"0": "MINIMUM", "1": "BASIC WL", "2": "BASIC", "3": "EN16931", "4": "EXTENDED"}


def profile_dirs(root):
    result = {}
    for d in sorted(os.listdir(root)):
        m = re.match(r"(\d)", d)
        if m and m.group(1) in PROFILES and os.path.isdir(os.path.join(root, d)):
            result[m.group(1)] = os.path.join(root, d)
    return result


def find(folder, pattern):
    hits = sorted(glob.glob(os.path.join(folder, pattern)))
    return hits[0] if hits else None


def xsd_types(folder):
    """complexType -> {element: (type, min, max)} from the RABIE schema; simpleType -> enumeration set (QDT)."""
    types, enums = {}, {}
    rabie = find(folder, "*ReusableAggregateBusinessInformationEntity*.xsd")
    if rabie:
        for ct in ET.parse(rabie).getroot().iter(XS + "complexType"):
            elements = {}
            for el in ct.iter(XS + "element"):
                elements[el.get("name") or el.get("ref")] = (el.get("type", ""), el.get("minOccurs", "1"), el.get("maxOccurs", "1"))
            types[ct.get("name")] = elements
    for qdt in glob.glob(os.path.join(folder, "*QualifiedDataType*.xsd")) + glob.glob(os.path.join(folder, "*UnqualifiedDataType*.xsd")):
        for st in ET.parse(qdt).getroot().iter(XS + "simpleType"):
            values = {e.get("value") for e in st.iter(XS + "enumeration")}
            if values:
                enums[st.get("name")] = values
    return types, enums


def _norm(expr):
    # code list references are renumbered between releases: cl[@id=4], $codeValue4
    expr = re.sub(r"cl\[@id=\d+\]", "cl[@id=#]", expr or "")
    expr = re.sub(r"\$codeValue\d+", "$codeValue#", expr)
    return re.sub(r"\s+", "", expr)


def sch_asserts(folder):
    """rule code (the [BR-xx] prefix of the message, else the assert id) -> {"checks": {(context, test)}, "text"}.
    Assert ids are not stable between releases (1.08 FX-SCH-A-nnnnnn, 1.09 BR-xx), the rule code in the message is."""
    sch = find(folder, "*.sch")
    result = {}
    if not sch:
        return result
    root = ET.parse(sch).getroot()
    for rule in root.iter(SCH + "rule"):
        context = rule.get("context", "")
        for kind in ("assert", "report"):
            for a in rule.iter(SCH + kind):
                text = " ".join("".join(a.itertext()).split())
                m = re.match(r"\[([^\]]+)\]", text)
                # generic structure checks ("Element 'ram:ID' must occur exactly 1 times") have no rule code and are
                # renumbered between releases: identify them by context and test instead of the id
                key = m.group(1) if m else "structure: %s %s" % (re.sub(r"\s+", " ", context).strip(), _norm(a.get("test", "")))
                entry = result.setdefault(key, {"checks": set(), "text": text, "context": context})
                entry["checks"].add((_norm(context), _norm(a.get("test"))))
    return result


def codedb(folder):
    path = find(folder, "*codedb.xml")
    result = {}
    if path:
        for cl in ET.parse(path).getroot().iter("cl"):
            result[cl.get("id")] = [e.get("value") for e in cl.iter("enumeration")]
    return result


def short(values, limit=25):
    values = sorted(values)
    text = ", ".join("`%s`" % v for v in values[:limit])
    return text + (" … (+%d)" % (len(values) - limit) if len(values) > limit else "")


def diff_profile(name, old, new, out):
    out.append("## %s\n" % name)
    ot, oe = xsd_types(old)
    nt, ne = xsd_types(new)
    lines = []
    for t in sorted(set(ot) | set(nt)):
        a, b = ot.get(t), nt.get(t)
        if a is None:
            lines.append("- new type `%s`: %s" % (t, short(b)))
            continue
        if b is None:
            lines.append("- removed type `%s`" % t)
            continue
        for el in sorted(set(a) | set(b)):
            if el not in a:
                lines.append("- `%s`: new element `%s` (%s, %s..%s)" % (t, el, *b[el]))
            elif el not in b:
                lines.append("- `%s`: removed element `%s`" % (t, el))
            elif a[el] != b[el]:
                lines.append("- `%s/%s`: %s..%s `%s` -> %s..%s `%s`" % (t, el, a[el][1], a[el][2], a[el][0], b[el][1], b[el][2], b[el][0]))
    for t in sorted(set(oe) | set(ne)):
        a, b = oe.get(t, set()), ne.get(t, set())
        if a != b:
            lines.append("- enumeration `%s`: added %s; removed %s" % (t, short(b - a) or "–", short(a - b) or "–"))
    out.append("### XSD\n")
    out.extend(lines or ["No changes."])
    out.append("")

    oa, na = sch_asserts(old), sch_asserts(new)
    added = sorted(k for k in na if k not in oa)
    removed = sorted(k for k in oa if k not in na)
    changed = sorted(k for k in na if k in oa and na[k]["checks"] != oa[k]["checks"])
    text_only = sorted(k for k in na if k in oa and k not in changed and na[k]["text"] != oa[k]["text"])
    out.append("### Schematron (%d rules, was %d)\n" % (len(na), len(oa)))
    for k in added:
        out.append("- added `%s` (`%s`): %s" % (k, na[k]["context"][:120], na[k]["text"][:300]))
    for k in removed:
        out.append("- removed `%s`: %s" % (k, oa[k]["text"][:200]))
    for k in changed:
        old_tests = sorted(t for _, t in oa[k]["checks"])
        new_tests = sorted(t for _, t in na[k]["checks"])
        if old_tests == new_tests:
            out.append("- `%s`: same test, other context: %s" % (k, na[k]["text"][:160]))
        else:
            out.append("- changed `%s`: %s<br>old: `%s`<br>new: `%s`" % (k, na[k]["text"][:200], " | ".join(old_tests)[:300], " | ".join(new_tests)[:300]))
    if text_only:
        out.append("- message text changed only: %s" % short(text_only, 40))
    if not (added or removed or changed or text_only):
        out.append("No changes.")
    out.append("")

    oc, nc = codedb(old), codedb(new)
    out.append("### Code lists in codedb.xml\n")
    lines = []
    for k in sorted(set(oc) | set(nc), key=lambda x: int(x) if x.isdigit() else 0):
        a, b = set(oc.get(k, [])), set(nc.get(k, []))
        if a != b:
            sample = short(b or a, 6)
            lines.append("- list %s (e.g. %s): added %s; removed %s" % (k, sample, short(b - a) or "–", short(a - b) or "–"))
    out.extend(lines or ["No changes."])
    out.append("")


def diff_codelists(old, new, out):
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "codelists"))
    import generate  # reuse the xlsx reader of the code list generator

    out.append("## EN 16931 code list workbook\n")
    out.append("`%s` -> `%s`\n" % (os.path.basename(old), os.path.basename(new)))

    def sheets(path):
        import zipfile
        with zipfile.ZipFile(path) as z:
            return re.findall(r'<sheet [^>]*name="([^"]+)"', z.read("xl/workbook.xml").decode("utf-8"))

    for sheet in sheets(new):
        if sheet == "Index":
            continue
        try:
            a = {(r[0] or "").strip() for r in generate.read_sheet(old, sheet)[1:] if r and r[0]}
        except SystemExit:
            a = set()
        b = {(r[0] or "").strip() for r in generate.read_sheet(new, sheet)[1:] if r and r[0]}
        if a != b:
            out.append("- sheet `%s`: added %s; removed %s" % (sheet, short(b - a) or "–", short(a - b) or "–"))
    out.append("")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("old")
    ap.add_argument("new")
    ap.add_argument("--codelists", nargs=2, metavar=("OLD_XLSX", "NEW_XLSX"))
    args = ap.parse_args()
    out = ["# Spec diff\n", "`%s` -> `%s`\n" % (args.old, args.new)]
    old_dirs, new_dirs = profile_dirs(args.old), profile_dirs(args.new)
    for key in sorted(set(old_dirs) | set(new_dirs)):
        if key not in old_dirs or key not in new_dirs:
            out.append("## %s\n\nOnly in %s.\n" % (PROFILES[key], "new" if key in new_dirs else "old"))
            continue
        diff_profile(PROFILES[key], old_dirs[key], new_dirs[key], out)
    if args.codelists:
        diff_codelists(args.codelists[0], args.codelists[1], out)
    print("\n".join(out))


if __name__ == "__main__":
    main()
