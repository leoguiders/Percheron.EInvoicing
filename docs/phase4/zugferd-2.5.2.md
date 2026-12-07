# ZUGFeRD 2.5.2 / Factur-X 1.09.2

Info package of August 4, 2026 (valid from September 1, 2026). Only the schemas and Schematron/XSLT
(Apache-2.0) are in the repository (`documentation/zugferd252de/Schema`); specification, samples, code list
workbook and logos need AWV e.V. consent for redistribution and are kept local (see `.gitignore`).

## Spec diff against ZUGFeRD 2.4 / Factur-X 1.08

Generated with `tools/specdiff/specdiff.py`, full output in [specdiff-2.4-2.5.2.md](specdiff-2.4-2.5.2.md)
(the code list workbook part needs the local info packages).

### XSD (EXTENDED only, MINIMUM to EN16931 unchanged)

| Change | Impact |
|---|---|
| `ram:SpecifiedFinancialAdjustment` (`ActualAmount`, `Reason`) in `HeaderTradeSettlement`, 0..n | new model element |
| `ram:ManufacturerTradeParty` in `TradeProduct`, 0..1 | new model element |
| `ram:PayerSpecifiedDebtorFinancialInstitution/ram:BICID` in payment means, 0..1 | new model element |
| `ram:AccountName` in `PayerPartyDebtorFinancialAccount`, 0..1 | new model element |
| Line monetary summation and `LineTotalAmount`, line `ApplicableTradeTax/CategoryCode` and `TypeCode`, `ApplicableProductCharacteristic/Description` and `Value` become optional | GROUP/INFORMATION sub-lines (BT-X-8) without amounts or tax; reader must tolerate absence, writer must not invent values |

### Schematron

- MINIMUM no longer checks the VAT category rules BR-IC-* / BR-O-* and the PersonName/DepartmentName rule.
- BASIC WL to EXTENDED: new CII syntax rules CII-SR-467 to CII-SR-476 (one payment means type code/text across all
  payment means, payment reference at most once, IBAN or proprietary ID for credit transfers (not in EXTENDED),
  at most one tax category, rate and ActualAmount per allowance/charge; EN16931 warnings: at most one line
  reference document with type 130, at most one name/attachment over all documents with type 916);
  BR-CO-25 and BR-CO-27 and BR-FX-EN-04 removed; several rules made stricter (e.g. BR-18 now requires a non-empty name).
- EXTENDED: the VAT breakdown and total rules are replaced by BR-FXEXT-* variants that only sum lines with BT-X-8
  `DETAIL` (or no subtype), BR-FXEXT-12 for GROUP lines, BR-FXEXT-CO-16 includes amounts collected on behalf of
  third parties (BT-179).

### Code lists (EN 16931 code lists v17b, used from May 15, 2026)

- Currency: `XCG` (Caribbean guilder) added, `ANG` and `BGN` (Bulgaria joined the euro) removed.
- ICD `0245` to `0248`, EAS `0242`, `0245`, `0246`, `0248` added.
- The workbook now also contains the Factur-X lists (line status, language, incoterms, transport mode, ...).

## Current library against the 2.5.2 samples

Local run (`baseline.py --include-local`): of 57 valid XML samples all 57 still validate after a roundtrip, of
61 PDFs 60 (the remaining one is `XRECHNUNG_Betriebskostenabrechnung`, as for 2.4). Mustang 2.26.0 already checks
the ZF 2.5 rules. None of the samples uses the new EXTENDED elements.

## Work items

1. Code lists v17b (`CurrencyCodes.XCG`, `ANG`/`BGN` obsolete, ICD/EAS). Done: the generator reads the genericode
   files of the European Commission (CC BY 4.0), committed in `documentation/en16931-codelists`.
2. EXTENDED model: financial adjustments, manufacturer party, payer bank BIC and account name (reader + writer +
   profile gate + test). Done (CII writer/reader). Found on the way: the payer account carried `ProprietaryID` (no
   schema allows it) and `AccountName` from COMFORT up (only EXTENDED 2.5 allows it); both fixed.
3. Optional line amounts and taxes for GROUP/INFORMATION lines (reader/writer, BR-FXEXT-*). Done: the reader
   already left absent amounts and taxes empty, the writer already omitted the line tax without category; it no
   longer calculates a line net amount for GROUP/INFORMATION lines in EXTENDED. The six 2.5.2 samples with sub-lines
   (only local, not in the repository) roundtrip without losses and validate with Mustang.
4. Writer checks for CII-SR-467 to CII-SR-476. Done: the CII writer already met all rules except CII-SR-470; for
   credit transfers (30, 58) outside EXTENDED it now writes the proprietary ID only when there is no IBAN.
   CII-SR-474 is met (one line object identifier outside EXTENDED). CII-SR-475/476 are warnings counting over all
   supporting documents; the writer keeps several named documents and attachments.
5. Data that is silently lost on a roundtrip although the result still validates. Done for findings 20 to 26 (see the validation baseline).
