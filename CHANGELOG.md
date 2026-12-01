# Changelog

Changes compared to ZUGFeRD-csharp 18.0.1, the version Percheron.EInvoicing was forked from.
Bug fixes from the validation baseline are listed in `docs/validation/baseline.md`.

## Unreleased

### Behaviour changes

- `InvoiceDescriptor.Save(Stream, ...)` and `InvoicePdfProcessor.SaveToPdf*` now run the built-in plausibility checks
  like `Save(string filename, ...)` always did. Invoices that violate them (e.g. XRechnung without seller contact,
  tax types other than VAT outside EXTENDED, ZUGFeRD 2.0 BASIC WL) throw instead of being written.
  Opt-out: `InvoiceOptionsBuilder.Create().SkipValidation().Build()`.
- ZUGFeRD 2.0/2.3 CII: elements that the MINIMUM or BASIC profile does not allow are no longer written.
- Seller contact: `DepartmentName` is only written when `PersonName` is empty (CII-SR-465).

### New API

- `InvoiceFormatOptions.SkipValidation`, `InvoiceOptionsBuilder.SkipValidation()`
- `InvoicePdfProcessor.SaveToPdf`/`SaveToPdfAsync` overloads with `InvoiceFormatOptions`
- `InvoiceDescriptor.SpecificationIdentifier` (BT-24)
- `FinancialCard.NetworkId`
