# Validation baseline (2026-11-30)

Starting point for Phase 2: how the library behaves against the official validators before any functional change.
Base: `main` at `44d70e3`. Raw results per file: [baseline-results.csv](baseline-results.csv).
The CSV is updated with every fix, so its git history shows what each change improved; the figures below are the original baseline.

## Setup

| Tool | Version | Used for |
|---|---|---|
| KoSIT validator | 1.6.3 | UBL and XRechnung CII |
| XRechnung configuration | 2026-08-31 (XRechnung 3.0.2) | rules for the KoSIT validator |
| Mustang | 2.26.0 (rules `ZF_250`, i.e. ZUGFeRD 2.5) | other CII (ZUGFeRD/Factur-X) and PDF/A |
| KoSIT XRechnung test suite | v2026-08-31 | 86 official XRechnung test invoices |

Versions and checksums are pinned in [`tools/validation/validators.json`](../../tools/validation/validators.json).

Three sets:

- **original** – the official samples as published. Checks the corpus and the validators.
- **roundtrip** – each sample loaded with `InvoiceDescriptor.Load` (or `InvoicePdfProcessor.LoadFromPdf`) and written again
  with the detected version, profile and format.
- **generate** – the unit-test invoice (`InvoiceProvider`) written for every version (1.0, 2.0, 2.3), profile and format.

The key figure is the roundtrip of samples whose original is valid: every failure there is caused by the library.

## Result

| Corpus | Samples | Original valid | Roundtrip valid | Library error on load/save |
|---|---:|---:|---:|---:|
| ZUGFeRD 2.4 samples (XML) | 55 | 50 | **40 / 50** | 2 |
| ZUGFeRD 2.4 samples (PDF) | 55 | 54 | **40 / 54** | 2 |
| ZUGFeRD 2.3.3 samples (XML) | 39 | 35 | **30 / 35** | 2 |
| KoSIT XRechnung test suite | 86 | 86 | **33 / 86** | 2 |
| `demodata/` (legacy, own test files) | 31 | 14 | 7 / 14 | 1 |

ZUGFeRD/Factur-X CII is mostly fine. XRechnung, especially UBL, is the weak spot: 53 of 86 official test invoices
no longer validate after a roundtrip.

Current state (after the fixes below, `baseline-results.csv`): ZUGFeRD 2.4 XML 50 / 50, PDF 53 / 54, ZUGFeRD 2.3.3
35 / 35, KoSIT XRechnung test suite 86 / 86, `demodata/` 14 / 14. The table above is the report at the fork. The generated PDFs are valid PDF/A-3 wherever the XML is valid.

## Findings (library)

Ordered by number of affected samples. Each line is a candidate issue/PR.

Fixed so far: 1, 2, 3, 4 (ZUGFeRD 2.3+), 5, 6, 7 (empty `unitCode` only, see 7a), 7a, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 26, 27.

| # | Finding | Rule | Affected | Area |
|---|---|---|---:|---|
| 1 | CII writer omits the mandatory (possibly empty) `ram:ApplicableHeaderTradeDelivery` when there is no delivery data | XSD | 27 (20 XRechnung, 7 FeRD) | CII writer 2.3 |
| 2 | UBL writer puts `cac:AddressLine` (BT-162/165) before `cbc:CityName`; the UBL schema expects it after `CountrySubentity` | XSD | 13 | UBL writer |
| 3 | Absent optional code lists are read as enum value `0` and written back as `0`: `ReceivableSpecifiedTradeAccountingAccount/TypeCode`, `AdditionalDocumentReference/DocumentTypeCode` | FX-SCH-A-000949, UBL-SR-43 | 17 | readers (enum default) |
| 4 | BASIC WL samples cannot be written: `UnsupportedException: Invalid profile used for ZUGFeRD 2.x invoice` | – | 6 (+ generated) | profile handling |
| 5 | Empty elements written (e.g. `ram:Description`) | PEPPOL-EN16931-R008 | 5 | CII writer |
| 6 | UBL `cac:CardAccount` without the mandatory `cbc:NetworkID` | XSD | 3 | UBL writer |
| 7 | Unit codes: unknown code (e.g. `MTS`) is lost; sub-invoice lines without unit get `unitCode=""` | BR-CL-23 | 2 (37 lines) | code lists, UBL writer |
| 8 | XRechnung extension and CVD documents are not recognised (`Unsupported profile for ZUGFeRD version 21`, `No ZUGFeRD invoice reader was able to parse this file`) | – | 2 (+1 demodata) | readers / format detection |
| 9 | VAT category `O` (not subject to VAT): line VAT rate written, breakdown rate missing | BR-O-05, BR-DE-14 | 2 | UBL writer |
| 10 | Single cases: tax representative (BR-18/BR-56), amount due (BR-CO-16), allowance percentage (PEPPOL-R042), `cbc:ItemClassificationCode` position (XSD) | various | 4 | UBL writer |

Found after later fixes (previously hidden behind XSD errors, because the KoSIT validator runs the
schematron rules only on schema-valid documents):

| # | Finding | Rule | Affected | Area |
|---|---|---|---:|---|
| 11 | UBL tax representative (BG-11): name and VAT identifier are lost on roundtrip, city and postcode written empty | BR-18, BR-56 | 10 | UBL reader/writer |
| 12 | Empty `cbc:CompanyID` written in UBL | PEPPOL-EN16931-R008 | 2 | UBL writer |
| 13 | `InvoiceDescriptor.Save(Stream, ...)` skips `Validate()`; only `Save(string filename, ...)` runs the profile and XRechnung checks. Fixed: all save paths including PDF validate; opt-out via `InvoiceFormatOptions.SkipValidation` | – | – | API behaviour |
| 14 | UBL item net price does not equal gross price minus price discount | PEPPOL-EN16931-R046 | 2 | UBL writer |
| 7a | Unit codes missing from `QuantityCodes` are lost on read, e.g. `MTS` or the Rec 21 codes without `X` prefix in ZUGFeRD 2.0 (`CT`, `BO`, `BC`); the 2.0 reader does not read `PackageQuantity/@unitCode` at all. Until finding 7 these were hidden behind `unitCode=""`. Fixed: `QuantityCodes` is generated from the full Rec 20/21 list (`tools/codelists`), the 2.0 reader reads the package and charge-free unit codes, unknown numeric codes are no longer parsed as enum numbers | – | 3 | code lists, 2.0 reader |
| 18 | XRechnung extension: third-party payments (BG-DEX-09, UBL `cac:PrepaidPayment`) are not modelled and get lost, so the totals no longer add up (BR-CO-16, BR-DEX-09). Fixed: `InvoiceDescriptor.ThirdPartyPayments`/`AddThirdPartyPayment()`, written to UBL invoices (CreditNote has no `PrepaidPayment`, XRechnung defines no CII binding). `05.01a` now validates; BR-CO-16 remains a warning there, as the extension intends | BR-DEX-09 | 1 | model, UBL reader/writer |
| 27 | ZUGFeRD 1.0 roundtrips and generated invoices were invalid: `PaymentReference` written after `InvoiceCurrencyCode`, `currencyID` on `CalculationPercent` (XSD); `AssociatedDocumentLineDocument` dropped when empty and comment lines without `SpecifiedSupplyChainTradeSettlement` (1.0 Schematron). Not visible before because the generate set had no 1.0. Fixed: all five 1.0 samples and the generated BASIC/COMFORT/EXTENDED invoices are valid | XSD, 1.0 Schematron | 5 | 1.0 writer |
| 19 | XRechnung CVD (Clean Vehicles Directive): CVD invoices were written as standard XRechnung and lost the vehicle category, so the CVD rules were silently no longer applied. CVD needs no new model: it uses BT-12, BT-17, BT-158 with scheme `CVD` and the item attribute `cva`. Fixed: the CVD identifier is kept, `DesignatedProductClassificationClassCodes.CVD` added; both CVD test invoices validate in the CVD scenario (BR-CL-13 warning as in the originals) | BR-DE-CVD-* | 2 | identifier, code list |

Generated invoices (`InvoiceProvider`) additionally show:

| # | Finding | Rule | Area |
|---|---|---|---|
| 15 | Profile gates for MINIMUM: `ram:GlobalID` (2.3) and `ram:IncludedNote` (2.0) are written although the MINIMUM schema does not allow them. Fixed: party IDs, address details, contact, delivery date, payment means, VAT breakdown, line items and totals other than the MINIMUM ones are gated in both CII writers | XSD | CII writers |
| 16 | ZUGFeRD 2.0 BASIC writes `ram:SellerAssignedID` where the schema expects `ram:Name` first; also why BASIC WL stays blocked for 2.0. Fixed: item IDs/description, contact, payment information, account name and BIC are EN16931+ only | XSD | 2.0 writer |
| 17 | Contact with both `PersonName` and `DepartmentName` (BT-41 twice). Mustang treats it as an error; the KoSIT XRechnung configuration rejects the document. Fixed: for the seller only `PersonName` is written when both are set (`Contact.OrgUnit` is lost in that case) | CII-SR-465 | CII writers |

ZUGFeRD 2.0 MINIMUM follows the current Factur-X MINIMUM rules, which is what Mustang checks. The official ZUGFeRD 2.0
MINIMUM schema (shared with BASIC WL) contradicts them: it requires the VAT breakdown and line total and only allows
document type 751.

Notes on open findings: finding 10 (BR-CO-16) turned out to be part of finding 8: the test invoice 05.01a uses the
XRechnung extension, whose rules relax BR-CO-16, and loses the extension identifier on write.
Finding 8 also covers UBL documents that use the XRechnung extension (`SubInvoiceLine`):
the writer replaces the extension specification identifier with the standard one, so the standard scenario rejects
the sub-invoice lines (UBL-CR-646).

## Data lost on roundtrip

A valid roundtrip is not necessarily lossless. For every XML roundtrip `baseline.py` compares the leaf elements and
attributes of the original with the written document; the column `lost` in `baseline-results.csv` counts the leaf
paths that occur less often afterwards. The CI job fails if an entry loses more than in the committed file.
All lost paths: [roundtrip-losses.md](roundtrip-losses.md). A path can also be reported because an element moved;
each case needs a look. UBL credit note element names count as the corresponding invoice names.

| Corpus | XML roundtrips | with losses | lost leaf paths |
|---|---:|---:|---:|
| ZUGFeRD 2.4 | 55 | 4 | 4 |
| ZUGFeRD 2.3.3 | 39 | 5 | 6 |
| KoSIT XRechnung test suite | 86 | 8 | 25 |
| `demodata/` | 29 | 16 | 70 |

Findings (20 to 24 and 26 fixed, 25 not a library issue, others open):

| # | Lost data | Files | Area |
|---|---|---:|---|
| 20 | Gross price (`GrossPriceProductTradePrice/ChargeAmount`, `BasisQuantity`). Fixed: EN16931 writes BT-148 whenever it is set, XRechnung when it is consistent with the net price (PEPPOL-EN16931-R046) | 36 | CII writer |
| 21 | Seller tax registration (`SellerTradeParty/SpecifiedTaxRegistration`) in MINIMUM/BASIC samples. Fixed: the seller's fiscal number (BT-32, `FC`) is written in all profiles, as Factur-X allows | 9 | CII writer |
| 22 | UBL: order line reference (BT-132), payee name and identifier (BG-10), seller identifier (BT-29), tender or lot reference (BT-17), external attachment URI (BT-124), preceding invoice references (BG-3), VAT point date and its code (BT-7, BT-8), payment means text (BT-82, at most once per UBL-SR-46), line accounting reference (BT-133; the reader no longer moves it to BT-19), item standard identifier (BT-157), country of origin (BT-159), delivery location identifier scheme (BT-71-1). Fixed. Left: a second non-GLN seller identifier (model limit), `04.03a` repeats sub-line ID `3.9.40.` and the reader keeps only the first | 2–15 each | UBL reader/writer |
| 23 | CII EXTENDED: ship-to electronic address, tax currency exchange, line-level additional documents (BG-X-3), line quotation reference, product instances with serial number (BT-X-307). Fixed (new API, see CHANGELOG). Line documents with type code 130 go to BT-128 unless they carry data BT-128 cannot hold in EXTENDED (line ID, name, URI, date, attachment); `ReferenceTypeCode` is now written after `Name`/`AttachmentBinaryObject` as the schema requires. Left: ZUGFeRD 2.0 (26) | 1–6 each | CII reader/writer |
| 24 | ZUGFeRD 1.0 EXTENDED: package quantity, product characteristics (with type code, new `ApplicableProductCharacteristic.TypeCode`), included products, allowance percentage and basis amount, payment discount period, header references, ship-to contact; service charge amounts lacked the currency. Fixed. Header reference type is UNCL 1153 in `TypeCode` (= `ReferenceTypeCode` in the model), package units are written as UNCL 7065 codes (`CT`, not `XCT`). Left: allowance basis quantity (not modelled); `ZUGFeRD_1p0_COMFORT_Rabatte` uses the allowance basis amount, which 1.0 allows in EXTENDED only | 2 | 1.0 reader/writer |
| 25 | UBL credit notes with an invoice type code (326, 384 in the BR-DE-17 mutation tests) were counted as entirely lost because they are written as `Invoice`. Not a library issue: UBL allows only credit note codes in `CreditNote` (BR-CL-01), and both originals are invalid. The loss check now compares the UBL credit note element names (`CreditNote`, `CreditNoteLine`, `CreditedQuantity`, ...) as the invoice names; the remaining path is an empty `PartyTaxScheme` in the mutated originals | 2 (demodata) | loss check |
| 26 | ZUGFeRD 2.0 reader/writer had no electronic addresses (`URIUniversalCommunication`). Fixed: seller (BT-34) and buyer (BT-49) from BASIC WL up, ship-to in EXTENDED (the 2.0 EN16931 Schematron forbids it there). Left: two demodata files use the withdrawn EAS code 9958 (Leitweg-ID, now 0204), which the code list no longer has, so the address is dropped on read | 2 | 2.0 reader/writer, code lists |

`SellerTradeParty/DefinedTradeContact/DepartmentName` is dropped on purpose when `PersonName` is present (finding 17).

## Findings (corpus)

Not caused by the library, but relevant for the test corpus:

- The FeRD XRechnung samples in both 2.3.3 and 2.4 (`XRECHNUNG_Einfach`, `_Elektron`, `_Reisekostenabrechnung`) are
  rejected by the current KoSIT configuration (CII-SR-465, CII-SR-475/476). Their roundtrip is valid since finding 17. `XRECHNUNG_Betriebskostenabrechnung` matches no
  scenario.
- `Extended___SubInvoiceLines_Kaffee_Bundle_Set_Bsp4` (2.4) violates BR-S-05 in the original.
- 17 of 31 files in `demodata/` are invalid or match no current scenario (outdated XRechnung versions, deliberately broken
  test files). They are unsuitable as a validation corpus.
- Caveat: original XRechnung PDFs are checked with Mustang, their roundtrip XML with the stricter KoSIT validator.

## In CI

The workflow `.github/workflows/validation.yml` (job "Validator roundtrip") runs the baseline on every pull
request and compares it with `baseline-results.csv` (`tools/validation/compare_baseline.py`):

- an entry that is valid in the committed file and is not valid any more fails the job (regression);
- improvements and changed error IDs are reported as a warning and in the job summary; update
  `baseline-results.csv` in the same PR (copy `results.csv` from the job artifact or a local run).

## Reproduce

```bash
python3 tools/validation/fetch_validators.py ../validators          # downloads and verifies the pinned tools
python3 tools/validation/baseline.py --repo . --tools ../validators \
        --testsuite ../validators/testsuite --out ../baseline-out
```

Needs .NET SDK 10 and Java 17+. Runtime about 80 seconds. Writes `results.json` (all messages) and `results.csv`.
Compare with the committed results:

```bash
python3 tools/validation/compare_baseline.py docs/validation/baseline-results.csv ../baseline-out/results.csv
```

## Next steps

1. Fix findings 1–3 (largest effect, small changes) and compare against this baseline.
2. Turn the roundtrip into tests: one data-driven MSTest per official sample, validator run in a separate CI job.
3. XSD validation directly in the .NET tests (`XmlSchemaSet`), so the most common errors fail on every target incl. net48.
