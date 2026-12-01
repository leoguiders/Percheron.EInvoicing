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
- New member names: the code itself (default, e.g. `CNH`, `VATEX_EU_135_1`) or, for enums with descriptive
  names, the PascalCase official name (`"naming": "pascalName"`, e.g. `CustomsInvoice`). `memberNames` sets a
  name for single codes; a clash with an existing name stops the generator.
- Subsets of larger lists (`"obsoleteMissing": false`, e.g. `InvoiceType`, `AllowanceReasonCodes`): members
  outside the EN 16931 subset are kept without `[Obsolete]`, they may be valid in EXTENDED.

To update a list: put the new official file into `documentation/`, change `path` and `sha256` in
`codelists.json`, run the generator, build (the PublicAPI analyzers check the new members), run the tests and
the validation baseline.

Sources (all already in `documentation/`):

| Source | Enums |
|---|---|
| EN 16931 code lists v16 (xlsx) | `QuantityCodes`, `CountryCodes`, `CurrencyCodes`, `TaxExemptionReasonCodes`, `ElectronicAddressSchemeIdentifiers`, `GlobalIDSchemeIdentifiers`, `PaymentMeansTypeCodes`, `AllowanceReasonCodes`, `ChargeReasonCodes`, `SubjectCodes`, `ReferenceTypeCodes`, `InvoiceType`, `DesignatedProductClassificationClassCodes` |
| Factur-X 1.08 workbook, sheet "Codelists for XML" (EXTENDED lists) | `LineStatusCodes`, `TransportModeCodes`, `TradeDeliveryTermCodes` |
| UN/CEFACT code list schemas (Order-X 1.0, xsd) | `TaxCategoryCodes` (UNTDID 5305), `TaxTypes` (UNTDID 5153), `AccountingAccountTypeCodes` (EDIFICAS-EU) |

The xsd sources only contain codes. Existing members keep their documentation; a new code needs a name in
`names` in `codelists.json`.

Deliberately hand-written, because they are not an official code list or only a fixed subset with its own
meaning: `ContentCodes` (ZUGFeRD text codes), `LineStatusReasonCodes`, `AdditionalReferencedDocumentTypeCode`,
`DateTypeCodes`, `TaxRegistrationSchemeID`, and the library enums `Profile`, `ZUGFeRDVersion`, `ZUGFeRDFormats`,
`PaymentTermsType`.
