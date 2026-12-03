# CLAUDE.md

Guidance for AI agents (and humans) working in this repository.

## Project

Percheron.EInvoicing is an open-source (Apache-2.0) continuation of ZUGFeRD-csharp:
a .NET library to read and write ZUGFeRD, Factur-X and XRechnung (CII and UBL) e-invoices.
Main consumers run on .NET Framework 4.8, so Framework compatibility is a hard requirement.

## Layout

- `Percheron.EInvoicing.sln` – solution with all buildable projects.
- `Percheron.EInvoicing/` – core library (model, readers, writers, validator).
- `Percheron.EInvoicing.Pdf/` – PDF/A-3 embedding and extraction (PDFsharp-extended).
- `Percheron.EInvoicing.Render/` – HTML rendering (Scriban), `Render.Demo` sample app.
- `*.Test/` – MSTest projects.
- `Percheron.EInvoicing.Excel*/` – currently broken upstream; not part of the solution.
- `documentation/`, `demodata/` – vendored specifications and sample files (third-party terms, see NOTICE.txt).
- `docs/` – user documentation; `docs/validation/` holds the validation baseline.
- `tools/validation/` – validation baseline: pinned validators (`validators.json`), `fetch_validators.py`, `baseline.py`.
- `tools/check_license_headers.py` – license header check (rules in `.licenserc.json`), runs in CI.
- `tools/specdiff/specdiff.py` – spec diff between two Factur-X schema folders (phase 4), reports in `docs/phase4/`.
- `tools/codelists/` – code list generator: `codelists.json` (pinned sources, enum mapping), `generate.py`.
- `tools/Percheron.EInvoicing.Baseline/` – console helper that writes library output for the baseline (not in the solution).

## Build and test

```bash
dotnet build Percheron.EInvoicing.sln -c Release
dotnet test  Percheron.EInvoicing.sln -c Release --framework net8.0
```

The net48 test targets build everywhere but run only on Windows (CI matrix).

## Rules

- Targets: libraries `netstandard2.0;net462;net48;net8.0`, tests `net8.0;net48`.
  No APIs beyond netstandard2.0 in library code; modern C# syntax is fine (LangVersion latest + PolySharp).
- Public API changes only via `PublicAPI.Unshipped.txt`; no breaking changes (behaviour changes only after agreement, listed in `CHANGELOG.md`). Undeclared changes fail the
  build (RS0016/RS0017). To declare new members:
  `dotnet format analyzers <project>.csproj --diagnostics RS0016 --severity info`; if it formats nothing,
  add the lines by hand in the same format (e.g. `Namespace.Type.Property.get -> string`), the build checks them.
  `PublicAPI.Shipped.txt` holds the API inherited from ZUGFeRD-csharp 18.0.1.
- Keep type names such as `ZUGFeRDVersion`/`ZUGFeRDFormats` (they name the standard).
- Every element: BT/BG reference in a comment, profile gate, element order per XSD.
- Every change: reader + writer for each affected version, test with an official sample file,
  validator run must be green.
- The CI job "Validator roundtrip" must not report regressions (validity, and the column `lost`: data dropped
  on roundtrip). When a change improves results, update
  `docs/validation/baseline-results.csv` in the same PR (run `tools/validation/baseline.py`, copy `results.csv`; never with `--include-local`, the local
  ZUGFeRD 2.5.2 samples are not in the repository).
- Never handwrite code lists: enums listed in `tools/codelists/codelists.json` are generated
  (`python3 tools/codelists/generate.py`, CI runs it with `--check`). Existing members keep their value,
  codes dropped from the official list become `[Obsolete]`, never removed. Never edit vendored spec files in
  `documentation/` or `demodata/`.
- Existing upstream license headers stay untouched. New `.cs` files use the standard Apache header
  (`Licensed under the Apache License, Version 2.0 ...`), not the ASF header.
- Mechanical changes (renames, formatting) go in separate commits from functional changes.
- Ports from other forks name their origin (repository and commit) in the commit message.
- Preserve existing line endings and BOMs when editing files (some upstream files use CRLF).
- Scripts: prefer Python over PowerShell.
- Default branch is `main`.
