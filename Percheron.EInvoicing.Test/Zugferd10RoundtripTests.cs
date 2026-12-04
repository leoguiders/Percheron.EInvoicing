/*
 * Copyright 2026 The Percheron.EInvoicing contributors
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *   http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Schema;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 24: ZUGFeRD 1.0 roundtrips were schema-invalid (PaymentReference after InvoiceCurrencyCode, a currency
    /// on CalculationPercent, missing AssociatedDocumentLineDocument and comment line settlement) and lost EXTENDED data.
    /// </summary>
    [TestClass]
    public class Zugferd10RoundtripTests : TestBase
    {
        private const string Schema = @"..\..\..\..\documentation\zugferd10\Schema\ZUGFeRD1p0.xsd";
        private const string Ram = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:12";


        private static MemoryStream _save(InvoiceDescriptor desc, Profile profile)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version1, profile);
            ms.Position = 0;
            return ms;
        } // !_save()


        private static InvoiceDescriptor _create()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.PaymentReference = "RE-4711";
            desc.AddTradeAllowance(280m, CurrencyCodes.EUR, 5.6m, 2m, "Rechnungsrabatt 1", TaxTypes.VAT, TaxCategoryCodes.S, 19m);
            desc.AddLogisticsServiceCharge(3m, "Transportkosten", TaxTypes.VAT, TaxCategoryCodes.S, 19m);
            desc.AddAdditionalReferencedDocument("A456123", null, new DateTime(2013, 8, 2), referenceTypeCode: ReferenceTypeCodes.VN);
            desc.ShipTo = new Party { Name = "MUSTER-MARKT", Street = "HAUPTSTRASSE 44", Postcode = "31157", City = "SARSTEDT", Country = CountryCodes.DE };
            desc.ShipToContact = new Contact { OrgUnit = "8211" };
            desc.AddTradePaymentTerms("2 % Skonto", null, PaymentTermsType.Skonto, 14, 2m);

            TradeLineItem line = desc.TradeLineItems[0];
            line.AddTradeAllowance(CurrencyCodes.EUR, null, 0.02m, null, "Artikelrabatt 2"); // no basis amount, no percentage
            line.SetPackageQuantity(4m, QuantityCodes.XCT);
            line.ApplicableProductCharacteristics.Add(new ApplicableProductCharacteristic { TypeCode = "PACKAGING_TYPE", Description = "Verpackungsart", Value = "BO" });
            line.IncludedReferencedProducts.Add(new IncludedReferencedProduct
            {
                GlobalID = new GlobalID(GlobalIDSchemeIdentifiers.GLN, "4123456001035"),
                SellerAssignedID = "JOG103",
                Name = "Erdbeer 20 x 150g Becher",
                UnitQuantity = 20m,
                UnitCode = QuantityCodes.C62
            });

            desc.AddTradeLineCommentItem("Wichtige Information");
            return desc;
        } // !_create()


        private List<string> _schemaErrors(Stream stream)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(stream);
            XmlSchemaSet schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
            schemas.Add(null, _makeSurePathIsCrossPlatformCompatible(Schema));
            doc.Schemas.Add(schemas);
            List<string> errors = new List<string>();
            doc.Validate((sender, args) => errors.Add(args.Message));
            return errors;
        } // !_schemaErrors()


        [TestMethod]
        [DataRow(Profile.Basic)]
        [DataRow(Profile.Comfort)]
        [DataRow(Profile.Extended)]
        public void Zugferd10InvoiceIsSchemaValid(Profile profile)
        {
            List<string> errors = _schemaErrors(_save(_create(), profile));
            Assert.IsEmpty(errors, String.Join(Environment.NewLine, errors));
        } // !Zugferd10InvoiceIsSchemaValid()


        [TestMethod]
        public void EveryLineHasAssociatedDocumentAndSettlement()
        {
            // ZUGFeRD 1.0 Schematron: both must occur exactly once per line, also in comment lines
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(), Profile.Extended));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", Ram);
            foreach (XmlNode line in doc.SelectNodes("//ram:IncludedSupplyChainTradeLineItem", ns))
            {
                Assert.AreEqual(1, line.SelectNodes("ram:AssociatedDocumentLineDocument", ns).Count);
                Assert.AreEqual(1, line.SelectNodes("ram:SpecifiedSupplyChainTradeSettlement", ns).Count);
            }
        } // !EveryLineHasAssociatedDocumentAndSettlement()


        [TestMethod]
        public void ExtendedDataSurvivesTheRoundtrip()
        {
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(_create(), Profile.Extended));

            Assert.AreEqual("RE-4711", loaded.PaymentReference);
            TradeAllowance allowance = loaded.GetTradeAllowances().Single(a => a.Reason == "Rechnungsrabatt 1");
            Assert.AreEqual(2m, allowance.ChargePercentage);
            Assert.AreEqual(280m, allowance.BasisAmount);

            AdditionalReferencedDocument reference = loaded.AdditionalReferencedDocuments.Single();
            Assert.AreEqual("A456123", reference.ID);
            Assert.AreEqual(ReferenceTypeCodes.VN, reference.ReferenceTypeCode);
            Assert.AreEqual(new DateTime(2013, 8, 2), reference.IssueDateTime);

            Assert.AreEqual("8211", loaded.ShipToContact?.OrgUnit);
            Assert.AreEqual(14, loaded.GetTradePaymentTerms().Single(t => t.PaymentTermsType == PaymentTermsType.Skonto).DueDays);

            TradeLineItem line = loaded.TradeLineItems.First(l => l.Name == "Trennblätter A4");
            Assert.AreEqual(4m, line.PackageQuantity);
            Assert.AreEqual(QuantityCodes.XCT, line.PackageUnitCode);
            ApplicableProductCharacteristic characteristic = line.ApplicableProductCharacteristics.Single();
            Assert.AreEqual("PACKAGING_TYPE", characteristic.TypeCode);
            Assert.AreEqual("BO", characteristic.Value);
            IncludedReferencedProduct product = line.IncludedReferencedProducts.Single();
            Assert.AreEqual("4123456001035", product.GlobalID.ID);
            Assert.AreEqual("JOG103", product.SellerAssignedID);
            Assert.AreEqual(20m, product.UnitQuantity);

            // a line allowance without basis amount and percentage keeps them empty and the currency of its amount
            AbstractTradeAllowanceCharge lineAllowance = line.GetTradeAllowanceCharges().Single(a => a.Reason == "Artikelrabatt 2");
            Assert.IsNull(lineAllowance.BasisAmount);
            Assert.IsNull(lineAllowance.ChargePercentage);
            Assert.AreEqual(CurrencyCodes.EUR, lineAllowance.Currency);
        } // !ExtendedDataSurvivesTheRoundtrip()


        [TestMethod]
        public void ExtendedOnlyDataIsNotWrittenInComfort()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(), Profile.Comfort));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", Ram);
            Assert.IsNull(doc.SelectSingleNode("//ram:PackageQuantity", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:ApplicableProductCharacteristic", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:IncludedReferencedProduct", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:SpecifiedTradeAllowanceCharge/ram:CalculationPercent", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:SpecifiedTradeAllowanceCharge/ram:BasisAmount", ns));
            Assert.IsNotNull(doc.SelectSingleNode("//ram:SpecifiedLogisticsServiceCharge/ram:AppliedAmount[@currencyID='EUR']", ns));
        } // !ExtendedOnlyDataIsNotWrittenInComfort()


        [TestMethod]
        public void PackageUnitIsWrittenAsUncl7065Code()
        {
            // ZUGFeRD 1.0 uses CT, not the Rec 21 form XCT
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(), Profile.Extended));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", Ram);
            Assert.AreEqual("CT", doc.SelectSingleNode("//ram:PackageQuantity/@unitCode", ns)?.Value);
        } // !PackageUnitIsWrittenAsUncl7065Code()
    }
}
