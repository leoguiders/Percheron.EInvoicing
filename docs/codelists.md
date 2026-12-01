# Code lists

Enums that represent official code lists are generated, not written by hand.

- `tools/codelists/codelists.json` pins the source files (path in `documentation/`, sha256) and maps each enum
  to a sheet and its columns. Legacy values that are still accepted on read (e.g. `PCE` for `C62`) are listed
  there as well.
- `python3 tools/codelists/generate.py` regenerates the enum files and adds new members to
  `PublicAPI.Unshipped.txt`. Only the Python standard library is needed.
- CI runs `python3 tools/codelists/generate.py --check` and fails if a generated file is out of date.

Compatibility rules:

- The numeric value of an existing member never changes. The generator takes the values from
  `PublicAPI.Shipped.txt`/`PublicAPI.Unshipped.txt`; new members get the next free values.
- A code that disappears from the official list stays in the enum and is marked `[Obsolete]`.
- Every member carries `[EnumStringValue]` with the official code, so members like `_10` write `10`.

To update a list: put the new official file into `documentation/`, change `path` and `sha256` in
`codelists.json`, run the generator, build (the PublicAPI analyzers check the new members), run the tests and
the validation baseline.

Generated so far: `QuantityCodes` (UN/ECE Rec 20/21). Further enums follow.
