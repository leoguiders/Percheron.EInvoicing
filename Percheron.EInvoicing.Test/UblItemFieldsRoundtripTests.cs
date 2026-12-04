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
using System.IO;
using System.Linq;
using System.Xml;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 22 (remaining fields): UBL lost the VAT point date (BT-7), the payment means text (BT-82),
    /// the line accounting reference (BT-133), the item standard identifier (BT-157), the country of origin (BT-159),
    /// the VAT point date code (BT-8) and the delivery location identifier scheme (BT-71-1).
    /// The reader also put line accounting references into the document level (BT-19).
    /// </summary>
    [TestClass]
    public class UblItemFieldsRoundtripTests : TestBase
    {
        private static MemoryStream _save(InvoiceDescriptor desc)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            ms.Position = 0;
            return ms;
        } // !_save()


        private static InvoiceDescriptor _create(InvoiceType type)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Type = type;
            foreach (Tax tax in desc.GetApplicableTradeTaxes())
            {
                tax.SetTaxPointDate(new DateTime(2026, 11, 15)); // BT-7
            }
            desc.AddReceivableSpecifiedTradeAccountingAccount("KST-HEAD"); // BT-19
            desc.TradeLineItems[0].AddReceivableSpecifiedTradeAccountingAccount("KST-4711"); // BT-133
            desc.TradeLineItems[0].OriginTradeCountry = CountryCodes.IT; // BT-159
            return desc;
        } // !_create()


        [TestMethod]
        [DataRow(InvoiceType.Invoice)]
        [DataRow(InvoiceType.CreditNote)]
        public void FieldsSurviveTheRoundtrip(InvoiceType type)
        {
            InvoiceDescriptor original = _create(type);
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(original));

            Assert.IsTrue(loaded.GetApplicableTradeTaxes().All(t => t.TaxPointDate == new DateTime(2026, 11, 15)));
            Assert.AreEqual("Zahlung per SEPA Überweisung.", loaded.PaymentMeans.Information);
            CollectionAssert.AreEqual(new[] { "KST-HEAD" }, loaded.GetReceivableSpecifiedTradeAccountingAccounts().Select(a => a.TradeAccountID).ToArray());
            CollectionAssert.AreEqual(new[] { "KST-4711" }, loaded.TradeLineItems[0].ReceivableSpecifiedTradeAccountingAccounts.Select(a => a.TradeAccountID).ToArray());
            Assert.AreEqual(CountryCodes.IT, loaded.TradeLineItems[0].OriginTradeCountry);
            Assert.AreEqual(original.TradeLineItems[0].GlobalID.ID, loaded.TradeLineItems[0].GlobalID.ID);
            Assert.AreEqual(original.TradeLineItems[0].GlobalID.SchemeID, loaded.TradeLineItems[0].GlobalID.SchemeID);
            Assert.IsNull(loaded.TradeLineItems[1].OriginTradeCountry);
            Assert.AreEqual(0, loaded.TradeLineItems[1].ReceivableSpecifiedTradeAccountingAccounts.Count);
        } // !FieldsSurviveTheRoundtrip()


        [TestMethod]
        [DataRow(InvoiceType.Invoice, "Invoice-2", "cbc:Note", "cbc:DocumentCurrencyCode")]
        [DataRow(InvoiceType.CreditNote, "CreditNote-2", "cbc:IssueDate", "cbc:CreditNoteTypeCode")]
        public void FieldsAreWrittenInUblOrder(InvoiceType type, string rootNamespace, string taxPointPredecessor, string taxPointSuccessor)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(type)));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
            ns.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");

            XmlNode taxPoint = doc.SelectSingleNode("/*/cbc:TaxPointDate", ns);
            Assert.AreEqual("2026-11-15", taxPoint?.InnerText);
            Assert.IsNotNull(taxPoint.SelectSingleNode("preceding-sibling::" + taxPointPredecessor, ns));
            Assert.IsNotNull(taxPoint.SelectSingleNode("following-sibling::" + taxPointSuccessor, ns));

            Assert.AreEqual("Zahlung per SEPA Überweisung.", doc.SelectSingleNode("/*/cac:PaymentMeans/cbc:PaymentMeansCode/@name", ns)?.Value);

            XmlNode line = doc.SelectSingleNode("/*/cac:InvoiceLine | /*/cac:CreditNoteLine", ns);
            XmlNode accountingCost = line.SelectSingleNode("cbc:AccountingCost", ns);
            Assert.AreEqual("KST-4711", accountingCost?.InnerText);
            Assert.IsNotNull(accountingCost.SelectSingleNode("preceding-sibling::cbc:LineExtensionAmount", ns));

            XmlNode item = line.SelectSingleNode("cac:Item", ns);
            XmlNode standardId = item.SelectSingleNode("cac:StandardItemIdentification/cbc:ID", ns);
            Assert.AreEqual("0160", standardId?.Attributes["schemeID"]?.Value);
            Assert.AreEqual("IT", item.SelectSingleNode("cac:OriginCountry/cbc:IdentificationCode", ns)?.InnerText);
            Assert.IsNotNull(item.SelectSingleNode("cac:OriginCountry/following-sibling::cac:ClassifiedTaxCategory", ns));
            Assert.IsNotNull(item.SelectSingleNode("cac:StandardItemIdentification/following-sibling::cac:OriginCountry", ns));
        } // !FieldsAreWrittenInUblOrder()

        [TestMethod]
        public void PaymentMeansTextIsWrittenOnlyOnce()
        {
            // UBL-SR-46: payment means text (BT-82) at most once, even with several credit transfer accounts
            InvoiceDescriptor desc = _create(InvoiceType.Invoice);
            desc.AddCreditorFinancialAccount("DE02120300000000202051", "BYLADEM1001");
            desc.AddCreditorFinancialAccount("DE02500105170137075030", "INGDDEFFXXX");

            XmlDocument doc = new XmlDocument();
            doc.Load(_save(desc));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
            ns.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");

            Assert.IsTrue(doc.SelectNodes("/*/cac:PaymentMeans", ns).Count >= 2);
            Assert.AreEqual(1, doc.SelectNodes("/*/cac:PaymentMeans/cbc:PaymentMeansCode/@name", ns).Count);
        } // !PaymentMeansTextIsWrittenOnlyOnce()

        [TestMethod]
        [DataRow(DateTypeCodes.InvoiceDate, "3")]
        [DataRow(DateTypeCodes.DeliveryDate, "35")]
        [DataRow(DateTypeCodes.PaymentDate, "432")]
        public void VatPointDateCodeSurvivesTheRoundtrip(DateTypeCodes code, string ublCode)
        {
            // BT-8 is written as InvoicePeriod/DescriptionCode with the UBL codes, and only without BT-7 (BR-CO-3)
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            foreach (Tax tax in desc.GetApplicableTradeTaxes())
            {
                tax.SetTaxPointDate(null, code);
            }

            XmlDocument doc = new XmlDocument();
            doc.Load(_save(desc));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
            ns.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");
            Assert.AreEqual(ublCode, doc.SelectSingleNode("/*/cac:InvoicePeriod/cbc:DescriptionCode", ns)?.InnerText);
            Assert.IsNull(doc.SelectSingleNode("/*/cbc:TaxPointDate", ns));

            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(desc));
            Assert.IsTrue(loaded.GetApplicableTradeTaxes().All(t => t.DueDateTypeCode == code && t.TaxPointDate == null));
        } // !VatPointDateCodeSurvivesTheRoundtrip()


        [TestMethod]
        public void VatPointDateCodeIsNotWrittenTogetherWithVatPointDate()
        {
            InvoiceDescriptor desc = _create(InvoiceType.Invoice);
            desc.GetApplicableTradeTaxes()[0].DueDateTypeCode = DateTypeCodes.DeliveryDate;

            XmlDocument doc = new XmlDocument();
            doc.Load(_save(desc));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
            ns.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");
            Assert.IsNotNull(doc.SelectSingleNode("/*/cbc:TaxPointDate", ns));
            Assert.IsNull(doc.SelectSingleNode("/*/cac:InvoicePeriod/cbc:DescriptionCode", ns));
        } // !VatPointDateCodeIsNotWrittenTogetherWithVatPointDate()


        [TestMethod]
        public void DeliveryLocationSchemeSurvivesTheRoundtrip()
        {
            // BT-71-1
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.ShipTo = new Party
            {
                ID = new GlobalID(GlobalIDSchemeIdentifiers.GLN, "4000001987658"),
                Name = "Lager Nord",
                Street = "Hafenstr. 1",
                Postcode = "28195",
                City = "Bremen",
                Country = CountryCodes.DE
            };

            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(desc));
            Assert.AreEqual("4000001987658", loaded.ShipTo.ID.ID);
            Assert.AreEqual(GlobalIDSchemeIdentifiers.GLN, loaded.ShipTo.ID.SchemeID);
        } // !DeliveryLocationSchemeSurvivesTheRoundtrip()
    }
}
