# Percheron.EInvoicing

Read and write ZUGFeRD, Factur-X and XRechnung e-invoices in .NET, including .NET Framework 4.6.2+.
Open-source (Apache-2.0) continuation of [ZUGFeRD-csharp](https://github.com/stephanstapel/ZUGFeRD-csharp).

> **Status:** work in progress. No packages have been published to NuGet yet.

## Origin

ZUGFeRD-csharp was created by Stephan Stapel in 2013 and maintained by him and many contributors until November 30, 2026. Its development continues commercially as FactoorSharp. Percheron.EInvoicing continues the open-source code base under the Apache License 2.0 and keeps the full version history of the original project. See [NOTICE.txt](NOTICE.txt) for attribution.

Percheron.EInvoicing is maintained independently and is not affiliated with Stephan Stapel, STwo Industries GmbH, FeRD or FNFE-MPE.

## Goals

- Keep supporting .NET Framework 4.6.2+ alongside .NET Standard 2.0 and modern .NET.
- Follow new versions of ZUGFeRD/Factur-X and XRechnung, validated against the official validators and sample files.
- Keep the public API stable so that existing ZUGFeRD-csharp users can migrate with minimal changes.

## Changes compared to ZUGFeRD-csharp

Percheron.EInvoicing branched off the last upstream commit
[`a9975a8`](https://github.com/stephanstapel/ZUGFeRD-csharp/commit/a9975a8) (October 27, 2026, after release 18.0.1).
Details: [CHANGELOG.md](CHANGELOG.md) (behaviour and API), [docs/validation/baseline.md](docs/validation/baseline.md)
(every fix with the validator rule it addresses).

### Migrating from ZUGFeRD-csharp

| ZUGFeRD-csharp | Percheron.EInvoicing |
|---|---|
| Package/namespace `s2industries.ZUGFeRD` | `Percheron.EInvoicing` |
| Package/namespace `s2industries.ZUGFeRD.PDF` | `Percheron.EInvoicing.Pdf` |

Type names such as `InvoiceDescriptor`, `ZUGFeRDVersion` and `ZUGFeRDFormats` are unchanged, and so are the names and
numeric values of all existing enum members. Check the behaviour changes below.

### Behaviour changes

- **Every save validates.** `InvoiceDescriptor.Save(Stream, ...)` and the PDF methods now run the built-in checks that
  only `Save(string filename, ...)` ran before (e.g. XRechnung seller contact BR-DE-2/5/6/7, invoice type BR-DE-17,
  tax types other than VAT only in EXTENDED). Opt-out: `InvoiceOptionsBuilder.Create().SkipValidation().Build()`.
- **Profile gates.** The CII writers (ZUGFeRD 2.0 and 2.3) no longer write elements that the MINIMUM or BASIC
  profile does not allow, and no empty elements for missing optional values.
- **Seller contact (CII-SR-465).** If both `Contact.Name` and `Contact.OrgUnit` are set, only `PersonName` is written
  for the seller.
- **Unknown codes** read as `null` instead of being parsed as the enum's numeric value (`unitCode="999"` used to
  become whatever member had the value 999). Absent optional codes stay absent instead of becoming `0`.

### Fixes

Found by roundtrip tests against the official validators (KoSIT validator with the XRechnung configuration, Mustang):

- **CII:** the mandatory `ram:ApplicableHeaderTradeDelivery` is always written; MINIMUM/BASIC outputs are
  schema-valid; ZUGFeRD 2.3+ BASIC WL invoices can be saved to a file.
- **UBL (XRechnung):** address line order and delivery address lines, no empty `CityName`/`PostalZone`/`CompanyID`,
  seller tax representative (BG-11) read and written per the UBL binding, mandatory `cbc:NetworkID` in
  `cac:CardAccount`, VAT category `O` rules, absent `BaseAmount` stays absent, one `CommodityClassification` per code,
  net price = gross price - discount (PEPPOL-EN16931-R046), no empty `unitCode`.
- **XRechnung extension and CVD:** documents with these specification identifiers are recognised; the extension
  identifier (BT-24) is kept on write (`InvoiceDescriptor.SpecificationIdentifier`).
- **ZUGFeRD 2.0 reader:** package and charge-free quantity unit codes are read.
- **TaxTypes:** `SIT` was a misspelling of the UNTDID 5153 code `STT`; `STT` added, `SIT` marked obsolete.

### Code lists

All enums that represent an official code list are generated from pinned official files
([docs/codelists.md](docs/codelists.md)), e.g. `QuantityCodes` now has the full UN/ECE Rec 20/21 (2162 instead of
169 codes), `SubjectCodes` and `ReferenceTypeCodes` the full UNTDID 4451/1153. Existing members keep name and value,
codes removed from a list are marked `[Obsolete]`.

### New API

- `InvoiceFormatOptions.SkipValidation`, `InvoiceOptionsBuilder.SkipValidation()`
- `InvoicePdfProcessor.SaveToPdf`/`SaveToPdfAsync` overloads with `InvoiceFormatOptions`
- `InvoiceDescriptor.SpecificationIdentifier` (BT-24)
- `FinancialCard.NetworkId`
- New code list members (see CHANGELOG)

### Platforms, build and quality assurance

- Targets: `netstandard2.0`, `net462`, `net48`, `net8.0`, `net10.0` (libraries); tests run on .NET 8/10 and, on Windows,
  .NET Framework 4.8.
- One solution (`Percheron.EInvoicing.sln`), modern C# on all targets (PolySharp), public API tracked with
  PublicApiAnalyzers (every API change is visible in the pull request).
- PDFsharp-extended 1.4.0; vulnerable transitive `System.Security.Cryptography.Pkcs` pinned to a patched version.
- CI on Linux and Windows, plus a validator roundtrip of the official sample files on every pull request
  ([docs/validation/baseline.md](docs/validation/baseline.md)).

Roundtrip results (load, save, validate) for samples whose original is valid:

| Corpus | At the fork | Now |
|---|---:|---:|
| ZUGFeRD 2.4 samples (XML) | 40 / 50 | 50 / 50 |
| ZUGFeRD 2.4 samples (PDF) | 40 / 54 | 53 / 54 |
| ZUGFeRD 2.3.3 samples (XML) | 30 / 35 | 35 / 35 |
| KoSIT XRechnung test suite | 33 / 86 | 85 / 86 |

Open: third-party payments of the XRechnung extension (one test invoice) and vehicle data of XRechnung CVD
invoices are not modelled yet. The `Percheron.EInvoicing.Excel` projects were already broken upstream and are not
part of the solution.

## Documentation

- [Getting started](docs/getting-started.md)
- [Profiles and formats](docs/profiles-and-formats.md)
- [ZUGFeRD details](docs/zugferd-details.md)
- [References](docs/references.md)

The documentation is inherited from ZUGFeRD-csharp and is being updated.

## Deutsch

Percheron.EInvoicing ist eine Open-Source-Bibliothek für .NET zum Erstellen und Lesen von E-Rechnungen in den Formaten ZUGFeRD, Factur-X und XRechnung. Sie führt die Codebasis von ZUGFeRD-csharp unter der Apache-Lizenz 2.0 weiter und unterstützt weiterhin das .NET Framework ab Version 4.6.2.

## License

Apache License 2.0, see [LICENSE.txt](LICENSE.txt) and [NOTICE.txt](NOTICE.txt).
