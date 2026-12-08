# Release check

`.github/workflows/release-check.yml` runs `check_releases.py` every Monday (and on demand via
"Run workflow"). It compares the versions this repository uses with the newest upstream releases:

| Source | In use | Upstream |
|---|---|---|
| KoSIT validator, XRechnung configuration, XRechnung test suite, Mustang | `tools/validation/validators.json` | latest GitHub release |
| ZUGFeRD (FeRD) | newest `documentation/zugferdNNNde` folder | https://www.ferd-net.de/download-zugferd |
| EN16931 code lists (EU) | genericode zip in `tools/codelists/codelists.json` | EU registry of supporting artefacts |

For each newer release it opens one issue titled `[Release-Check] <source> <version>` with the steps
to take. An issue with the same title, open or closed, is not opened again: closing it means "seen".
If a source cannot be read (page changed, site down), the run fails so the check does not go blind
silently.

Local run without opening issues:

```bash
python3 tools/upstream/check_releases.py --dry-run
```
