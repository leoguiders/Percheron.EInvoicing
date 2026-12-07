#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors
# Licensed under the Apache License, Version 2.0 (the "License"); see LICENSE.txt.
"""Generates the code list enums from the official code list files (phase 3).

Inputs:
  tools/codelists/codelists.json   which enum comes from which sheet of which pinned source file
  PublicAPI.Shipped/Unshipped.txt  numeric values of existing members; they never change
  the existing enum file           member name -> code mapping and the license header

Rules:
  - existing members keep name and value; members whose code is no longer in the source get [Obsolete]
  - new members get the next free values, in code order, and are added to PublicAPI.Unshipped.txt
  - members are written in code order, every member carries [EnumStringValue]
  - new member names: the code (default) or the PascalCase official name (naming = pascalName),
    memberNames overrides single codes; a name clash is an error
  - obsoleteMissing = false for subsets of larger lists: members outside the subset stay without [Obsolete]
  - extraMembers: members that are deliberately not part of the list (e.g. Unknown = 0); they must exist in
    PublicAPI*.txt, extraMemberDocs gives their documentation
  - sources of kind xsd (UN/CEFACT code list schemas) only carry codes; names come from the existing docs
    or, for new codes, from names in codelists.json
  - sources of kind genericode-zip: a zip of OASIS genericode files (the EN 16931 code lists as published by the
    European Commission); "member" names the file, columns are addressed by their Id (Code, Name, Remark);
    remarkLabels gives a remark column its documentation label, groupRules derive a group from the code
  - output is deterministic; --check fails if regenerating would change a file

Only the Python standard library is used (the xlsx is read with zipfile/ElementTree).
"""
import argparse
import hashlib
import json
import os
import re
import sys
import zipfile
import xml.etree.ElementTree as ET

NS = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main",
      "r": "http://schemas.openxmlformats.org/officeDocument/2006/relationships",
      "rel": "http://schemas.openxmlformats.org/package/2006/relationships"}
NAMESPACE = "Percheron.EInvoicing"
GENERATOR = "tools/codelists/generate.py"


# ---------------------------------------------------------------- xlsx reading

def _col_index(ref):
    letters = re.match(r"[A-Z]+", ref).group(0)
    n = 0
    for ch in letters:
        n = n * 26 + (ord(ch) - 64)
    return n - 1


def read_sheet(path, sheet_name):
    """Returns the rows of a worksheet as lists of strings (None for empty cells)."""
    with zipfile.ZipFile(path) as z:
        shared = []
        if "xl/sharedStrings.xml" in z.namelist():
            for si in ET.fromstring(z.read("xl/sharedStrings.xml")).findall("m:si", NS):
                shared.append("".join(t.text or "" for t in si.iter("{%s}t" % NS["m"])))
        wb = ET.fromstring(z.read("xl/workbook.xml"))
        rels = ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))
        targets = {r.get("Id"): r.get("Target") for r in rels.findall("rel:Relationship", NS)}
        target = None
        for s in wb.find("m:sheets", NS).findall("m:sheet", NS):
            if s.get("name") == sheet_name:
                target = targets[s.get("{%s}id" % NS["r"])]
        if target is None:
            raise SystemExit("sheet '%s' not found in %s" % (sheet_name, path))
        target = target.lstrip("/")
        if not target.startswith("xl/"):
            target = "xl/" + target
        rows = []
        for row in ET.fromstring(z.read(target)).find("m:sheetData", NS).findall("m:row", NS):
            values = {}
            for c in row.findall("m:c", NS):
                t = c.get("t")
                if t == "s":
                    v = shared[int(c.find("m:v", NS).text)]
                elif t == "inlineStr":
                    v = "".join(x.text or "" for x in c.iter("{%s}t" % NS["m"]))
                else:
                    node = c.find("m:v", NS)
                    v = node.text if node is not None else None
                    if v is not None and re.fullmatch(r"-?\d+\.0", v):
                        v = v[:-2]
                values[_col_index(c.get("r"))] = v
            if values:
                rows.append([values.get(i) for i in range(max(values) + 1)])
        return rows


# ---------------------------------------------------------------- existing state

def read_public_api(project_dir, enum):
    """member -> value from PublicAPI.Shipped.txt and PublicAPI.Unshipped.txt."""
    members = {}
    pattern = re.compile(r"^%s\.%s\.(\w+) = (-?\d+) -> %s\.%s$" % (re.escape(NAMESPACE), enum, re.escape(NAMESPACE), enum))
    for name in ("PublicAPI.Shipped.txt", "PublicAPI.Unshipped.txt"):
        path = os.path.join(project_dir, name)
        if os.path.exists(path):
            for line in open(path, encoding="utf-8-sig"):
                m = pattern.match(line.strip())
                if m:
                    members[m.group(1)] = int(m.group(2))
    return members


def read_existing_enum(path):
    """header comment, member -> code (EnumStringValue or member name), member -> summary lines (raw XML)."""
    if not os.path.exists(path):
        return None, {}, {}
    text = open(path, encoding="utf-8-sig").read()
    header = None
    m = re.match(r"\s*(/\*.*?\*/)", text, re.S)
    if m:
        header = m.group(1)
    start = re.search(r"\benum\s+\w+", text)
    body = text[text.index("{", start.end()) + 1:]
    codes = {}
    docs = {}
    pending = None
    doc = []
    in_summary = False
    for line in body.splitlines():
        s = line.strip()
        if s.startswith("///"):
            content = s[3:].strip()
            if content.startswith("<summary>"):
                in_summary = True
                content = content[len("<summary>"):].strip()
            if "</summary>" in content:
                content = content[:content.index("</summary>")].strip()
                if content:
                    doc.append(content)
                in_summary = False
                continue
            if in_summary and content:
                doc.append(content)
            continue
        a = re.match(r'\[EnumStringValue\("([^"]+)"', s)
        if a:
            pending = a.group(1)
            continue
        mm = re.match(r"(\w+)\s*(=\s*-?\d+)?\s*,?\s*$", s)
        if mm and not s.startswith("//"):
            codes[mm.group(1)] = pending if pending is not None else mm.group(1)
            docs[mm.group(1)] = doc
            pending = None
            doc = []
    return header, codes, docs


# ---------------------------------------------------------------- generation

def member_name(code):
    name = re.sub(r"[^A-Za-z0-9_]", "_", code)
    return name if re.match(r"[A-Za-z]", name) else "_" + name


def pascal_name(text):
    """'Bonus for works ahead of schedule' -> 'BonusForWorksAheadOfSchedule' (naming = pascalName)."""
    text = re.sub(r"[\u2019']", "", text)
    words = re.findall(r"[A-Za-z0-9]+", text)
    name = "".join(w[:1].upper() + w[1:].lower() for w in words)
    return name if re.match(r"[A-Za-z]", name) else "_" + name


def sort_key(code, mode):
    if mode == "numeric" and code.isdigit():
        return (0, int(code), code)
    return (1, code.upper(), code)


def xml_escape(s):
    return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def cs_string(s):
    return '"' + s.replace("\\", "\\\\").replace('"', '\\"') + '"'


def extract_block(rows, title, sheet):
    """Sheets with several lists side by side: the block whose title cell contains `title`.
    Returns the block's rows starting with its 'Code' header row, columns relative to the block."""
    for i, row in enumerate(rows):
        for j, cell in enumerate(row):
            if cell and cell.strip() == title:
                for k in range(i + 1, min(i + 6, len(rows))):
                    if j < len(rows[k]) and (rows[k][j] or "").strip() == "Code":
                        block = []
                        empty = 0
                        for row2 in rows[k:]:
                            cells = [(row2[x] if x < len(row2) else None) for x in range(j, j + 3)]
                            if not cells[0]:
                                empty += 1
                                if empty >= 5:
                                    break
                                continue
                            empty = 0
                            block.append(cells)
                        return block
    raise SystemExit("block '%s' not found in sheet '%s'" % (title, sheet))


def read_genericode(path, member):
    """Returns the rows of a genericode file inside a zip as a header row and value rows (None for absent values)."""
    with zipfile.ZipFile(path) as z:
        root = ET.fromstring(z.read(member))
    columns = [c.get("Id") for c in root.iter("Column")]
    rows = [columns]
    for row in root.iter("Row"):
        values = {v.get("ColumnRef"): v.findtext("SimpleValue") for v in row.findall("Value")}
        rows.append([values.get(c) for c in columns])
    return rows


def generate(repo, cfg, spec, check):
    src = cfg["sources"][spec["source"]]
    src_path = os.path.join(repo, src["path"])
    digest = hashlib.sha256(open(src_path, "rb").read()).hexdigest()
    if digest != src["sha256"]:
        raise SystemExit("%s: sha256 %s does not match the pinned %s" % (src["path"], digest, src["sha256"]))

    entries = {}
    if src.get("kind") == "xsd":
        # UN/CEFACT code list schema: codes only, the names come from the existing enum documentation
        for code in re.findall(r'<xsd:enumeration value="([^"]+)"', open(src_path, encoding="utf-8").read()):
            entries[code] = {"name": spec.get("names", {}).get(code, ""), "group": "", "remarks": []}
        rows = []
    elif src.get("kind") == "genericode-zip":
        rows = read_genericode(src_path, spec["member"])
    else:
        rows = read_sheet(src_path, spec["sheet"])
        if spec.get("block"):
            rows = extract_block(rows, spec["block"], spec["sheet"])
    header_row = rows[0] if rows else []
    col = {name: header_row.index(name) for name in header_row if name}
    for r in rows[1:]:
        code = (r[col[spec["codeColumn"]]] or "").strip() if col[spec["codeColumn"]] < len(r) else ""
        if not code:
            continue
        name = r[col[spec["nameColumn"]]] if col[spec["nameColumn"]] < len(r) else None
        group = r[col[spec["groupColumn"]]] if spec.get("groupColumn") and col[spec["groupColumn"]] < len(r) else None
        for pattern, rule_group in spec.get("groupRules", []):
            if re.fullmatch(pattern, code):
                group = rule_group
                break
        remarks = []
        for column in spec.get("remarkColumns", []):
            value = r[col[column]] if col[column] < len(r) else None
            if value and value.strip():
                label = spec.get("remarkLabels", {}).get(column, column)
                remarks.append("%s: %s" % (label, " ".join(value.split())))
        if code in entries:
            raise SystemExit("%s: duplicate code %s" % (spec["name"], code))
        entries[code] = {"name": " ".join((name or "").split()), "group": (group or "").strip(), "remarks": remarks}

    target = os.path.join(repo, spec["file"])
    project_dir = os.path.dirname(target)
    values = read_public_api(project_dir, spec["name"])
    header, existing_codes, existing_docs = read_existing_enum(target)
    if header is None:
        header = open(os.path.join(repo, "tools", "codelists", "header.txt"), encoding="utf-8").read().strip()

    # member -> (code, value, obsolete)
    members = {}
    code_to_member = {}
    for member, value in values.items():
        code = existing_codes.get(member, member)
        members[member] = {"code": code, "value": value}
        code_to_member[code] = member
    next_value = max(values.values(), default=-1) + 1
    added = []
    overrides = spec.get("memberNames", {})
    for code in sorted(entries, key=lambda c: sort_key(c, spec.get("sort"))):
        if code in code_to_member:
            continue
        if code in overrides:
            member = overrides[code]
        elif spec.get("naming") == "pascalName":
            member = pascal_name(entries[code]["name"])
        else:
            member = member_name(code)
        if member in members:
            raise SystemExit("%s: member name %s for code %s already used by code %s, add it to memberNames" % (spec["name"], member, code, members[member]["code"]))
        members[member] = {"code": code, "value": next_value}
        code_to_member[code] = member
        added.append(member)
        next_value += 1

    legacy = spec.get("legacyValues", {})
    for code in legacy:
        if code not in code_to_member:
            raise SystemExit("%s: legacy values for unknown code %s" % (spec["name"], code))

    out = ["﻿" + header, "", "// <auto-generated>",
           "// Generated by %s from %s." % (GENERATOR, src["title"]),
           "// Do not edit by hand: change tools/codelists/codelists.json and run the generator.",
           "// </auto-generated>", "", "using System;", "", "namespace %s" % NAMESPACE, "{", "    /// <summary>"]
    for line in spec["summary"]:
        out.append("    /// " + xml_escape(line))
    for line in spec.get("summaryXml", []):
        out.append("    /// " + line)
    where = ""
    if spec.get("sheet"):
        where += ", sheet '" + xml_escape(spec["sheet"]) + "'"
    if spec.get("block"):
        where += ", list '" + xml_escape(spec["block"]) + "'"
    out += ["    ///", "    /// Source: " + xml_escape(src["title"]) + where + ".", "    /// </summary>",
            "    public enum %s" % spec["name"], "    {"]
    ordered = sorted(members.items(), key=lambda kv: sort_key(kv[1]["code"], spec.get("sort")))
    obsolete_missing = spec.get("obsoleteMissing", True)
    extra_members = set(spec.get("extraMembers", []))
    for i, (member, m) in enumerate(ordered):
        code = m["code"]
        entry = entries.get(code)
        out.append("        /// <summary>")
        if entry is not None and not entry["name"] and existing_docs.get(member):
            for line in existing_docs[member]:  # source without names (xsd): keep the existing documentation
                out.append("        /// " + line)
        elif entry is not None:
            out.append("        /// " + xml_escape(entry["name"] or code))
            if entry["group"]:
                out.append("        /// (" + xml_escape(entry["group"]) + ")")
            for remark in entry["remarks"]:
                out.append("        /// " + xml_escape(remark))
        elif member in extra_members:
            docs = [xml_escape(line) for line in spec.get("extraMemberDocs", {}).get(member, [])]
            for line in docs or existing_docs.get(member) or ["Not part of the code list."]:
                out.append("        /// " + line)
        elif obsolete_missing:
            out.append("        /// No longer part of the code list.")
        else:
            out.append("        /// Not part of the EN 16931 subset of this code list.")
        out.append("        /// </summary>")
        if entry is None and obsolete_missing and member not in extra_members:
            out.append('        [Obsolete(%s)]' % cs_string("Code %s is no longer part of %s." % (code, src["title"])))
        args = [cs_string(code)] + [cs_string(v) for v in legacy.get(code, [])]
        out.append("        [EnumStringValue(%s)]" % ", ".join(args))
        out.append("        %s = %d%s" % (member, m["value"], "," if i < len(ordered) - 1 else ""))
        if i < len(ordered) - 1:
            out.append("")
    out += ["    }", "}", ""]
    content = "\n".join(out)

    changed = []
    old = open(target, encoding="utf-8").read() if os.path.exists(target) else None
    if old != content:
        changed.append(spec["file"])
        if not check:
            with open(target, "w", encoding="utf-8", newline="\n") as f:
                f.write(content)

    if added:
        unshipped = os.path.join(project_dir, "PublicAPI.Unshipped.txt")
        lines = open(unshipped, encoding="utf-8").read().splitlines() if os.path.exists(unshipped) else []
        new_lines = ["%s.%s.%s = %d -> %s.%s" % (NAMESPACE, spec["name"], m, members[m]["value"], NAMESPACE, spec["name"]) for m in added]
        merged = sorted(set(lines) | set(new_lines), key=lambda l: l.lower())
        changed.append(os.path.relpath(unshipped, repo))
        if not check:
            with open(unshipped, "w", encoding="utf-8", newline="\n") as f:
                f.write("\n".join(merged) + "\n")

    obsolete = sum(1 for name, m in members.items() if m["code"] not in entries and name not in spec.get("extraMembers", [])) if spec.get("obsoleteMissing", True) else 0
    print("%s: %d members (%d new, %d obsolete)" % (spec["name"], len(members), len(added), obsolete))
    return changed


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--repo", default=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")))
    ap.add_argument("--check", action="store_true", help="fail if the generated files are not up to date")
    ap.add_argument("--only", help="generate only this enum")
    args = ap.parse_args()
    cfg = json.load(open(os.path.join(args.repo, "tools", "codelists", "codelists.json"), encoding="utf-8"))
    changed = []
    for spec in cfg["enums"]:
        if args.only and spec["name"] != args.only:
            continue
        changed += generate(args.repo, cfg, spec, args.check)
    if args.check and changed:
        print("::error::Code list enums are not up to date, run %s: %s" % (GENERATOR, ", ".join(changed)))
        sys.exit(1)


if __name__ == "__main__":
    main()
