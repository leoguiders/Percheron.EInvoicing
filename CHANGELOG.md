# Changelog

Changes compared to ZUGFeRD-csharp, upstream commit `a9975a8` (October 27, 2026, after release 18.0.1), from which
Percheron.EInvoicing was forked.
Bug fixes from the validation baseline are listed in `docs/validation/baseline.md`.

## Unreleased

### Behaviour changes

- `InvoiceDescriptor.Save(Stream, ...)` and `InvoicePdfProcessor.SaveToPdf*` now run the built-in plausibility checks
  like `Save(string filename, ...)` always did. Invoices that violate them (e.g. XRechnung without seller contact,
  tax types other than VAT outside EXTENDED, ZUGFeRD 2.0 BASIC WL) throw instead of being written.
  Opt-out: `InvoiceOptionsBuilder.Create().SkipValidation().Build()`.
- ZUGFeRD 2.0/2.3 CII: elements that the MINIMUM or BASIC profile does not allow are no longer written.
- Seller contact: `DepartmentName` is only written when `PersonName` is empty (CII-SR-465).
- Reading codes: an unknown code is now `null` (or the enum default) instead of being parsed as the enum's
  numeric value, e.g. unit code `999` no longer becomes whatever member has the value 999.
- UBL reader: a line's `cbc:AccountingCost` (BT-133) now goes to the line's
  `ReceivableSpecifiedTradeAccountingAccounts` instead of the document's accounting accounts (BT-19).
- CII EXTENDED: line documents with type code 130 that carry a line ID, name, URI, date or attachment are written as
  `SpecifiedLineTradeAgreement/AdditionalReferencedDocument` (BG-X-3) instead of the line object identifier (BT-128),
  which cannot hold these in EXTENDED. The CII reader now reads BG-X-3, so other line documents are no longer dropped.
- ZUGFeRD 1.0: additional references follow the 1.0 specification. On header level the UNCL 1153 qualifier is written
  to and read from `TypeCode` (model: `ReferenceTypeCode`); a UNTDID 1001 `TypeCode` has no place in 1.0 and is not
  written. On line level `LineID` is the referenced document's line (`AdditionalReferencedDocument.LineID`), no longer
  the invoice line's own ID. Package units are written as UNCL 7065 codes (`CT`, not `XCT`).
- ZUGFeRD 1.0 reader: allowance basis amount and percentage stay `null` when absent (were `0`), a line allowance
  without basis amount takes the currency of its actual amount (was the enum default `AED`).
- XRechnung CVD: the CVD specification identifier (BT-24) is kept on write; CVD invoices were written as standard
  XRechnung, so validators no longer applied the CVD rules.
- CII: the payer account (`PayerPartyDebtorFinancialAccount`) no longer gets `ProprietaryID` (not in any schema) and
  gets `AccountName` only in EXTENDED (new in ZUGFeRD 2.5); both made COMFORT/BASIC invoices with a named or
  ID-carrying debtor account schema-invalid.
- CII EXTENDED: a GROUP or INFORMATION line (BT-X-8) without `LineTotalAmount` is written without line net amount
  (ZUGFeRD 2.5); the writer used to calculate one from price and quantity. Set `LineTotalAmount` when the invoice
  must also validate against ZUGFeRD 2.4 rules, which still require it.
- CII (ZUGFeRD 2.x, not EXTENDED): for credit transfers (payment means 30, 58) a creditor account with both IBAN
  and `BankAccount.ID` is written with the IBAN only (CII-SR-470, ZUGFeRD 2.5); the ID was written as well.

### Code lists

- Code list enums are generated from the official lists (`tools/codelists`). Existing members keep name and
  numeric value; codes dropped from a list are marked `[Obsolete]`.
- `QuantityCodes`: complete UN/ECE Rec 20 and Rec 21 (2162 codes instead of 169), from the EN16931 code lists v16.
- Also generated from the EN16931 code lists v16: `CountryCodes`, `CurrencyCodes` (+`CNH`), `TaxExemptionReasonCodes`
  (+`VATEX_EU_135_1`), `ElectronicAddressSchemeIdentifiers` (+1), `GlobalIDSchemeIdentifiers` (+4),
  `PaymentMeansTypeCodes`, `AllowanceReasonCodes`, `ChargeReasonCodes`, `SubjectCodes` (full UNTDID 4451, +374),
  `ReferenceTypeCodes` (full UNTDID 1153, +780), `InvoiceType` (+`CustomsInvoice`). The XML documentation of these
  enums now carries the official code names instead of the former hand-written texts.
- Further generated: `DesignatedProductClassificationClassCodes`, `LineStatusCodes` (+8), `TransportModeCodes`,
  `TradeDeliveryTermCodes`, `TaxCategoryCodes`, `TaxTypes`, `AccountingAccountTypeCodes`.
- Code lists updated to EN16931 code lists v17b (used from 2026-05-15, as in ZUGFeRD 2.5.2 / Factur-X 1.09.2), now read
  from the genericode files published by the European Commission: `CurrencyCodes.XCG` added, `ANG` and `BGN` marked
  `[Obsolete]`; `GlobalIDSchemeIdentifiers` +4 (0245 to 0248, `Icd0247` for the code without a name),
  `ElectronicAddressSchemeIdentifiers` +4 (0242, 0245, 0246, 0248).
- `DesignatedProductClassificationClassCodes.CVD`: vehicle category scheme of XRechnung CVD (not part of UNTDID 7143).
- `TaxTypes.SIT` is not a UNTDID 5153 code (misspelling of `STT`, state/provincial sales tax). `TaxTypes.STT` was
  added, `SIT` is marked `[Obsolete]`.

### New API

- `InvoiceFormatOptions.SkipValidation`, `InvoiceOptionsBuilder.SkipValidation()`
- `InvoicePdfProcessor.SaveToPdf`/`SaveToPdfAsync` overloads with `InvoiceFormatOptions`
- `InvoiceDescriptor.SpecificationIdentifier` (BT-24)
- `FinancialCard.NetworkId`
- EXTENDED: `InvoiceDescriptor.ShipToElectronicAddress`/`SetShipToElectronicAddress()`,
  `InvoiceDescriptor.TaxApplicableTradeCurrencyExchange` (uses the existing `TradeCurrencyExchange`),
  `TradeLineItem.QuotationReferencedDocument`/`SetQuotationReferencedDocument()`,
  `TradeLineItem.IndividualTradeProductInstances`/`AddIndividualTradeProductInstance()` (`TradeProductInstance`, BT-X-307)
- `ApplicableProductCharacteristic.TypeCode` (written and read by ZUGFeRD 1.0 EXTENDED)
- ZUGFeRD 2.5 EXTENDED: `InvoiceDescriptor.FinancialAdjustments`/`AddFinancialAdjustment()` (`FinancialAdjustment`,
  counts into the amount due, BR-FXEXT-CO-16), `TradeLineItem.Manufacturer` (`ManufacturerTradeParty`); the payer's
  `BankAccount.BIC` and `Name` are now written and read in EXTENDED
- `InvoiceDescriptor.ThirdPartyPayments`/`AddThirdPartyPayment()` (`ThirdPartyPayment`, XRechnung extension BG-DEX-09, UBL invoices only)
