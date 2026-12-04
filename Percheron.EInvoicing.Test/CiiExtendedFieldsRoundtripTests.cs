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
    /// Finding 23: CII EXTENDED lost the ship-to electronic address, the tax currency exchange, line-level additional
    /// document references (BG-X-3), the line quotation reference and the serial number (BT-X-307).
    /// </summary>
    [TestClass]
    public class CiiExtendedFieldsRoundtripTests : TestBase
    {
        private const string ExtendedSchema = @"..\..\..\..\documentation\zugferd252de\Schema\4_Factur-X_1.09.2_EXTENDED\Factur-X_1.09.2_EXTENDED.xsd";


        private static MemoryStream _save(InvoiceDescriptor desc, Profile profile = Profile.Extended)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, profile, ZUGFeRDFormats.CII);
            ms.Position = 0;
            return ms;
        } // !_save()


        private static InvoiceDescriptor _create()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.ShipTo = new Party { Name = "Lager Nord", Street = "Hafenstr. 1", Postcode = "28195", City = "Bremen", Country = CountryCodes.DE };
            desc.SetShipToElectronicAddress("999999999", ElectronicAddressSchemeIdentifiers.DunsNumber);
            desc.TaxApplicableTradeCurrencyExchange = new TradeCurrencyExchange(CurrencyCodes.EUR, CurrencyCodes.GBP, 0.87654m, new DateTime(2026, 11, 30));

            TradeLineItem line = desc.TradeLineItems[0];
            line.SetQuotationReferencedDocument("ANG987654", new DateTime(2026, 10, 1), "000020");
            line.AddIndividualTradeProductInstance("123456789123456789", "LOT-7");
            line.AdditionalReferencedDocuments.Add(new AdditionalReferencedDocument
            {
                ID = "LV 1.1.1.1.1.",
                LineID = "LV000001.1",
                TypeCode = AdditionalReferencedDocumentTypeCode.InvoiceDataSheet,
                Name = "Leistungsverzeichnis",
                ReferenceTypeCode = ReferenceTypeCodes.BD
            });
            line.AdditionalReferencedDocuments.Add(new AdditionalReferencedDocument
            {
                ID = "OBJ-1",
                TypeCode = AdditionalReferencedDocumentTypeCode.InvoiceDataSheet,
                ReferenceTypeCode = ReferenceTypeCodes.AAB
            });
            return desc;
        } // !_create()


        [TestMethod]
        public void ExtendedFieldsSurviveTheRoundtrip()
        {
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(_create()));

            Assert.AreEqual("999999999", loaded.ShipToElectronicAddress?.Address);
            Assert.AreEqual(ElectronicAddressSchemeIdentifiers.DunsNumber, loaded.ShipToElectronicAddress.ElectronicAddressSchemeID);

            TradeCurrencyExchange exchange = loaded.TaxApplicableTradeCurrencyExchange;
            Assert.IsNotNull(exchange);
            Assert.AreEqual(CurrencyCodes.EUR, exchange.SourceCurrency);
            Assert.AreEqual(CurrencyCodes.GBP, exchange.TargetCurrency);
            Assert.AreEqual(0.87654m, exchange.ConversionRate);
            Assert.AreEqual(new DateTime(2026, 11, 30), exchange.ConversionRateTimestamp);

            TradeLineItem line = loaded.TradeLineItems[0];
            Assert.AreEqual("ANG987654", line.QuotationReferencedDocument?.ID);
            Assert.AreEqual("000020", line.QuotationReferencedDocument.LineID);
            Assert.AreEqual(new DateTime(2026, 10, 1), line.QuotationReferencedDocument.IssueDateTime);
            Assert.AreEqual("123456789123456789", line.IndividualTradeProductInstances.Single().SupplierAssignedSerialID);
            Assert.AreEqual("LOT-7", line.IndividualTradeProductInstances.Single().BatchID);

            AdditionalReferencedDocument lv = line.AdditionalReferencedDocuments.Single(d => d.ID == "LV 1.1.1.1.1.");
            Assert.AreEqual("LV000001.1", lv.LineID);
            Assert.AreEqual("Leistungsverzeichnis", lv.Name);
            Assert.AreEqual(ReferenceTypeCodes.BD, lv.ReferenceTypeCode);
            Assert.AreEqual(ReferenceTypeCodes.AAB, line.AdditionalReferencedDocuments.Single(d => d.ID == "OBJ-1").ReferenceTypeCode);
        } // !ExtendedFieldsSurviveTheRoundtrip()


        [TestMethod]
        public void LineDocumentsGoToTheRightGroup()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create()));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");

            XmlNode line = doc.SelectSingleNode("//ram:IncludedSupplyChainTradeLineItem", ns);
            // a document with data BT-128 cannot hold stays in BG-X-3, a plain object identifier goes to BT-128
            Assert.AreEqual("LV 1.1.1.1.1.", line.SelectSingleNode("ram:SpecifiedLineTradeAgreement/ram:AdditionalReferencedDocument/ram:IssuerAssignedID", ns)?.InnerText);
            Assert.AreEqual("OBJ-1", line.SelectSingleNode("ram:SpecifiedLineTradeSettlement/ram:AdditionalReferencedDocument/ram:IssuerAssignedID", ns)?.InnerText);
        } // !LineDocumentsGoToTheRightGroup()


        [TestMethod]
        public void ExtendedInvoiceWithAllFieldsIsSchemaValid()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create()));
            XmlSchemaSet schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
            schemas.Add(null, _makeSurePathIsCrossPlatformCompatible(ExtendedSchema));
            doc.Schemas.Add(schemas);

            List<string> errors = new List<string>();
            doc.Validate((sender, args) => errors.Add(args.Message));
            Assert.IsEmpty(errors, String.Join(Environment.NewLine, errors));
        } // !ExtendedInvoiceWithAllFieldsIsSchemaValid()


        [TestMethod]
        public void ExtendedOnlyFieldsAreNotWrittenInEN16931()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(), Profile.Comfort));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");

            Assert.IsNull(doc.SelectSingleNode("//ram:ShipToTradeParty/ram:URIUniversalCommunication", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:TaxApplicableTradeCurrencyExchange", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:QuotationReferencedDocument", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:IndividualTradeProductInstance", ns));
            Assert.IsNull(doc.SelectSingleNode("//ram:SpecifiedLineTradeAgreement/ram:AdditionalReferencedDocument", ns));
            // EN16931 allows one object identifier per line (BT-128)
            Assert.AreEqual(1, doc.SelectNodes("//ram:IncludedSupplyChainTradeLineItem[1]/ram:SpecifiedLineTradeSettlement/ram:AdditionalReferencedDocument", ns).Count);
        } // !ExtendedOnlyFieldsAreNotWrittenInEN16931()
    }
}
