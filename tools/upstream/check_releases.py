#!/usr/bin/env python3
# Copyright 2026 The Percheron.EInvoicing contributors.
# Licensed under the Apache License, Version 2.0.
"""Check the upstream sources for releases newer than the ones this repository uses.

Compared sources and where the version in use comes from:

- KoSIT validator, XRechnung configuration, XRechnung test suite, Mustang:
  tools/validation/validators.json, against the latest GitHub release.
- ZUGFeRD (FeRD): the newest documentation/zugferdNNNde folder, against the version
  on https://www.ferd-net.de/download-zugferd.
- EN16931 code lists (EU): the genericode zip in tools/codelists/codelists.json, against the
  newest digital-genericodes-YYYY-MM-DD.zip on the EU registry page.

For every newer release an issue "[Release-Check] ..." is opened, once: an issue with the same
title (open or closed) is not opened again, so closing one means "seen". A source that cannot be
read makes the run fail, so a changed web page does not go unnoticed.

Usage:
  check_releases.py [--repo-root .] [--dry-run]

Environment: GITHUB_TOKEN (API requests and issues), GITHUB_REPOSITORY (owner/name).
"""

import argparse
import json
import os
import re
import sys
import urllib.error
import urllib.request

FERD_URL = "https://www.ferd-net.de/download-zugferd"
EU_CODELISTS_URL = ("https://ec.europa.eu/digital-building-blocks/sites/display/DIGITAL/"
                    "Registry+of+supporting+artefacts+to+implement+EN16931")
TITLE_PREFIX = "[Release-Check] "
USER_AGENT = "Percheron.EInvoicing release check (+https://github.com/leoguiders/Percheron.EInvoicing)"


def http_get(url, token=None, accept=None):
    headers = {"User-Agent": USER_AGENT}
    if accept:
        headers["Accept"] = accept
    if token:
        headers["Authorization"] = f"Bearer {token}"
    request = urllib.request.Request(url, headers=headers)
    with urllib.request.urlopen(request, timeout=60) as response:
        return response.read().decode("utf-8", errors="replace")


def github_json(path, token):
    return json.loads(http_get("https://api.github.com" + path, token, "application/vnd.github+json"))


def version_tuple(text):
    return tuple(int(p) for p in re.findall(r"\d+", text))


def padded(version, length=4):
    return tuple(version) + (0,) * (length - len(version))


# --- versions in use -------------------------------------------------------------------------

def pinned_validators(root):
    with open(os.path.join(root, "tools", "validation", "validators.json"), encoding="utf-8") as f:
        return json.load(f)


def ferd_version_in_use(root):
    """Newest documentation/zugferdNNNde folder: zugferd252de -> (2, 5, 2), zugferd22de -> (2, 2)."""
    versions = []
    for name in os.listdir(os.path.join(root, "documentation")):
        m = re.fullmatch(r"zugferd(\d+)de", name)
        if m:
            versions.append(tuple(int(c) for c in m.group(1)))
    if not versions:
        raise RuntimeError("no documentation/zugferdNNNde folder found")
    return max(versions, key=padded)


def eu_codelists_in_use(root):
    with open(os.path.join(root, "tools", "codelists", "codelists.json"), encoding="utf-8") as f:
        text = f.read()
    dates = re.findall(r"digital-genericodes-(\d{4}-\d{2}-\d{2})\.zip", text)
    if not dates:
        raise RuntimeError("no digital-genericodes-*.zip in tools/codelists/codelists.json")
    return max(dates)


# --- latest upstream versions ----------------------------------------------------------------

def latest_ferd(html):
    """Highest 'ZUGFeRD x.y.z' on the FeRD download page (link texts, no word boundary)."""
    versions = [version_tuple(v) for v in re.findall(r"ZUGFeRD\s+(\d+\.\d+(?:\.\d+)?)", html)]
    if not versions:
        raise RuntimeError("no 'ZUGFeRD x.y.z' found on the FeRD download page")
    return max(versions, key=padded)


def latest_eu_codelists(html):
    dates = re.findall(r"digital-genericodes-(\d{4}-\d{2}-\d{2})\.zip", html)
    if not dates:
        raise RuntimeError("no digital-genericodes-*.zip link found on the EU registry page")
    return max(dates)


def latest_release(repo, token, tag_prefix=""):
    releases = github_json(f"/repos/{repo}/releases?per_page=30", token)
    for release in releases:
        if release.get("draft") or release.get("prerelease"):
            continue
        if release["tag_name"].startswith(tag_prefix):
            return release
    if tag_prefix == "":
        tags = github_json(f"/repos/{repo}/tags?per_page=1", token)
        if tags:
            return {"tag_name": tags[0]["name"], "name": tags[0]["name"],
                    "html_url": f"https://github.com/{repo}/releases/tag/{tags[0]['name']}"}
    raise RuntimeError(f"no release found in {repo}")


# --- checks ----------------------------------------------------------------------------------

VALIDATOR_STEPS = (
    "1. Neue Datei laden und SHA-256 bilden.\n"
    "2. `tools/validation/validators.json` anpassen (Version, URL, `sha256`) – als eigener PR.\n"
    "3. Baseline laufen lassen, `docs/validation/baseline-results.csv` und `baseline.md` aktualisieren; "
    "geänderte Ergebnisse untersuchen.\n"
)


def check_github_tools(validators, token):
    """Yields (key, in_use, latest, url, steps)."""
    sources = [
        ("KoSIT-Validator", "itplr-kosit/validator", "", "kosit-validator", lambda t: t.lstrip("v")),
        ("XRechnung-Konfiguration (KoSIT)", "itplr-kosit/validator-configuration-xrechnung", "",
         "xrechnung-configuration", lambda t: t.lstrip("v")),
        ("XRechnung-Testsuite (KoSIT)", "itplr-kosit/xrechnung-testsuite", "", "xrechnung-testsuite",
         lambda t: t),
        ("Mustang", "ZUGFeRD/mustangproject", "core-", "mustang", lambda t: t[len("core-"):]),
    ]
    for label, repo, prefix, key, normalise in sources:
        in_use = validators[key]["version"]
        release = latest_release(repo, token, prefix)
        latest = normalise(release["tag_name"])
        if latest != in_use:
            name = release.get("name") or release["tag_name"]
            yield (f"{label} {latest}", in_use, f"{latest} ({name})", release["html_url"], VALIDATOR_STEPS)


def check_ferd(root):
    in_use = ferd_version_in_use(root)
    latest = latest_ferd(http_get(FERD_URL))
    if padded(latest) > padded(in_use):
        fmt = lambda v: ".".join(str(p) for p in v)
        steps = (
            "1. Infopaket laden, nach `documentation/zugferdNNNde` legen; nur Schemas und Schematron "
            "(Apache 2.0) committen, Spezifikation, Muster, Arbeitsmappe und Logos bleiben lokal.\n"
            "2. Spec-Diff mit `tools/specdiff/specdiff.py` gegen die bisherige Version, Analyse in "
            "`docs/phase4/`-Art mit Arbeitspaketen.\n"
            "3. Prüfen, ob das Release neue EN16931-Codelisten nutzt (dann Codelisten-Update).\n"
            "4. Pro Arbeitspaket ein PR.\n"
        )
        yield (f"ZUGFeRD {fmt(latest)}", fmt(in_use), fmt(latest), FERD_URL, steps)


def check_eu_codelists(root):
    in_use = eu_codelists_in_use(root)
    latest = latest_eu_codelists(http_get(EU_CODELISTS_URL))
    if latest > in_use:
        steps = (
            "Vereinbart: neue EU-Codelisten erst übernehmen, wenn ein unterstütztes ZUGFeRD-Release sie "
            "nutzt. Dann:\n"
            "1. Genericode-Zip nach `documentation/en16931-codelists/` legen.\n"
            "2. Pfad und `sha256` in `tools/codelists/codelists.json` anpassen, `generate.py` laufen lassen.\n"
            "3. Neue/entfernte Codes prüfen, Test ergänzen, CHANGELOG.\n"
        )
        yield (f"EN16931-Codelisten {latest}", in_use, latest, EU_CODELISTS_URL, steps)


# --- issues ----------------------------------------------------------------------------------

def existing_titles(repo, token):
    titles = set()
    for page in range(1, 11):
        items = github_json(f"/repos/{repo}/issues?state=all&per_page=100&page={page}", token)
        titles.update(i["title"] for i in items if "pull_request" not in i)
        if len(items) < 100:
            break
    return titles


def create_issue(repo, token, title, body):
    data = json.dumps({"title": title, "body": body}).encode("utf-8")
    request = urllib.request.Request(
        f"https://api.github.com/repos/{repo}/issues", data=data, method="POST",
        headers={"User-Agent": USER_AGENT, "Accept": "application/vnd.github+json",
                 "Authorization": f"Bearer {token}", "Content-Type": "application/json"})
    with urllib.request.urlopen(request, timeout=60) as response:
        return json.loads(response.read())["html_url"]


def issue_body(in_use, latest, url, steps):
    return (
        f"Der wöchentliche Release-Check hat eine neuere Version gefunden.\n\n"
        f"| | |\n|---|---|\n| Im Repo | {in_use} |\n| Neu | {latest} |\n| Quelle | {url} |\n\n"
        f"### Vorgehen\n\n{steps}\n"
        f"Schließen heißt „gesehen“: Ein Issue mit diesem Titel wird nicht erneut angelegt.\n\n"
        f"_Erstellt von `.github/workflows/release-check.yml` (`tools/upstream/check_releases.py`)._\n"
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--repo-root", default=".")
    parser.add_argument("--dry-run", action="store_true", help="report only, open no issues")
    args = parser.parse_args()

    token = os.environ.get("GITHUB_TOKEN")
    repo = os.environ.get("GITHUB_REPOSITORY")
    root = args.repo_root

    findings, errors = [], []
    checks = [
        ("GitHub releases", lambda: check_github_tools(pinned_validators(root), token)),
        ("FeRD", lambda: check_ferd(root)),
        ("EU code lists", lambda: check_eu_codelists(root)),
    ]
    for name, check in checks:
        try:
            findings.extend(check())
        except (urllib.error.URLError, RuntimeError, KeyError, ValueError, OSError) as e:
            errors.append(f"{name}: {e}")

    lines = ["## Release-Check", ""]
    if findings:
        lines += ["| Neu | Im Repo | Quelle |", "|---|---|---|"]
        lines += [f"| {latest} | {in_use} | {url} |" for _, in_use, latest, url, _ in findings]
    else:
        lines.append("Keine neueren Versionen gefunden.")
    if errors:
        lines += ["", "### Nicht lesbare Quellen", ""] + [f"- {e}" for e in errors]

    if findings and not args.dry_run:
        if not (token and repo):
            errors.append("GITHUB_TOKEN/GITHUB_REPOSITORY not set, cannot open issues")
        else:
            titles = existing_titles(repo, token)
            lines += ["", "### Issues", ""]
            for subject, in_use, latest, url, steps in findings:
                title = TITLE_PREFIX + subject
                if title in titles:
                    lines.append(f"- schon vorhanden: {title}")
                else:
                    lines.append(f"- angelegt: {create_issue(repo, token, title, issue_body(in_use, latest, url, steps))}")

    report = "\n".join(lines) + "\n"
    print(report)
    summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if summary:
        with open(summary, "a", encoding="utf-8") as f:
            f.write(report)
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
