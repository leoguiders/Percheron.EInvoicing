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
    /// ZUGFeRD 2.5.2 syntax rules CII-SR-467 to CII-SR-476 for the CII writer.
    /// </summary>
    [TestClass]
    public class CiiSyntaxRules252Tests : TestBase
    {
        private static XmlDocument _save(InvoiceDescriptor desc, Profile profile)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, profile, ZUGFeRDFormats.CII);
            ms.Position = 0;
            XmlDocument doc = new XmlDocument();
            doc.Load(ms);
            return doc;
        } // !_save()


        private static XmlNamespaceManager _ns(XmlDocument doc)
        {
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");
            return ns;
        } // !_ns()


        private static InvoiceDescriptor _withAccounts(PaymentMeansTypeCodes typeCode)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SetPaymentMeans(typeCode, "Zahlung");
            desc.AddCreditorFinancialAccount("DE02120300000000202051", "BYLADEM1001", id: "KTO-4711");
            desc.AddCreditorFinancialAccount("DE02500105170137075030", "INGDDEFFXXX");
            desc.PaymentReference = "RE-1";
            return desc;
        } // !_withAccounts()


        [TestMethod]
        [DataRow(PaymentMeansTypeCodes.SEPACreditTransfer)]
        [DataRow(PaymentMeansTypeCodes.CreditTransferNonSEPA)]
        public void CreditTransferHasEitherIbanOrProprietaryId(PaymentMeansTypeCodes typeCode)
        {
            // CII-SR-470
            XmlDocument doc = _save(_withAccounts(typeCode), Profile.Comfort);
            XmlNamespaceManager ns = _ns(doc);
            foreach (XmlNode account in doc.SelectNodes("//ram:PayeePartyCreditorFinancialAccount", ns))
            {
                bool iban = account.SelectSingleNode("ram:IBANID", ns) != null;
                bool proprietary = account.SelectSingleNode("ram:ProprietaryID", ns) != null;
                Assert.IsTrue(iban ^ proprietary);
            }
        } // !CreditTransferHasEitherIbanOrProprietaryId()


        [TestMethod]
        public void ProprietaryIdAloneIsKept()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SetPaymentMeans(PaymentMeansTypeCodes.CreditTransferNonSEPA, "Zahlung");
            desc.AddCreditorFinancialAccount(null, null, id: "KTO-4711");
            XmlDocument doc = _save(desc, Profile.Comfort);
            Assert.AreEqual("KTO-4711", doc.SelectSingleNode("//ram:PayeePartyCreditorFinancialAccount/ram:ProprietaryID", _ns(doc))?.InnerText);
        } // !ProprietaryIdAloneIsKept()


        [TestMethod]
        public void PaymentMeansAreConsistentAndReferenceOnce()
        {
            // CII-SR-467, CII-SR-468, CII-SR-469
            XmlDocument doc = _save(_withAccounts(PaymentMeansTypeCodes.SEPACreditTransfer), Profile.Comfort);
            XmlNamespaceManager ns = _ns(doc);
            Assert.AreEqual(1, doc.SelectNodes("//ram:SpecifiedTradeSettlementPaymentMeans/ram:TypeCode", ns).Cast<XmlNode>().Select(n => n.InnerText).Distinct().Count());
            Assert.AreEqual(1, doc.SelectNodes("//ram:SpecifiedTradeSettlementPaymentMeans/ram:Information", ns).Cast<XmlNode>().Select(n => n.InnerText).Distinct().Count());
            Assert.AreEqual(1, doc.SelectNodes("//ram:ApplicableHeaderTradeSettlement/ram:PaymentReference", ns).Count);
        } // !PaymentMeansAreConsistentAndReferenceOnce()


        [TestMethod]
        public void ExtendedKeepsIbanAndProprietaryId()
        {
            // CII-SR-470 is not part of the EXTENDED rules
            XmlDocument doc = _save(_withAccounts(PaymentMeansTypeCodes.SEPACreditTransfer), Profile.Extended);
            Assert.AreEqual("KTO-4711", doc.SelectSingleNode("//ram:PayeePartyCreditorFinancialAccount/ram:ProprietaryID", _ns(doc))?.InnerText);
        } // !ExtendedKeepsIbanAndProprietaryId()


        [TestMethod]
        [DataRow(Profile.Basic, 1)]
        [DataRow(Profile.Comfort, 1)]
        [DataRow(Profile.XRechnung, 1)]
        [DataRow(Profile.Extended, 2)]
        public void LineObjectIdentifiers(Profile profile, int expected)
        {
            // CII-SR-474 (EN16931, warning): one object identifier per line; EXTENDED allows several
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems[0].AddAdditionalReferencedDocument("OBJ-1", AdditionalReferencedDocumentTypeCode.InvoiceDataSheet, ReferenceTypeCodes.AAB);
            desc.TradeLineItems[0].AddAdditionalReferencedDocument("OBJ-2", AdditionalReferencedDocumentTypeCode.InvoiceDataSheet, ReferenceTypeCodes.AAB);

            XmlDocument doc = _save(desc, profile);
            XmlNamespaceManager ns = _ns(doc);
            int count = doc.SelectNodes("//ram:IncludedSupplyChainTradeLineItem[1]/ram:SpecifiedLineTradeSettlement/ram:AdditionalReferencedDocument", ns).Count;
            Assert.AreEqual(profile == Profile.Basic ? 0 : expected, count); // BASIC has no line object identifier
        } // !LineObjectIdentifiers()
    }
}
