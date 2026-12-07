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
    /// Finding 18: third party payments of the XRechnung extension (BG-DEX-09, UBL cac:PrepaidPayment) were not
    /// modelled, so the amount due no longer added up after a roundtrip (BR-DEX-09).
    /// </summary>
    [TestClass]
    public class ThirdPartyPaymentTests : TestBase
    {
        private const string ExtensionIdentifier = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0#conformant#urn:xeinkauf.de:kosit:extension:xrechnung_3.0";


        private static MemoryStream _save(InvoiceDescriptor desc, ZUGFeRDFormats format = ZUGFeRDFormats.UBL)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, Profile.XRechnung, format);
            ms.Position = 0;
            return ms;
        } // !_save()


        private static InvoiceDescriptor _create(InvoiceType type = InvoiceType.Invoice)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Type = type;
            desc.SpecificationIdentifier = ExtensionIdentifier;
            desc.AddThirdPartyPayment("MobilesBezahlen", 19.96m, "Mobiles Bezahlen (Anbieter A)");
            desc.AddThirdPartyPayment("MobilesBezahlen", 10m, "Mobiles Bezahlen (Anbieter B)");
            return desc;
        } // !_create()


        private static XmlNamespaceManager _ns(XmlDocument doc)
        {
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
            ns.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");
            return ns;
        } // !_ns()


        [TestMethod]
        public void ThirdPartyPaymentsSurviveTheRoundtrip()
        {
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(_create()));

            Assert.HasCount(2, loaded.ThirdPartyPayments);
            ThirdPartyPayment first = loaded.ThirdPartyPayments[0];
            Assert.AreEqual("MobilesBezahlen", first.TypeCode);
            Assert.AreEqual(19.96m, first.Amount);
            Assert.AreEqual("Mobiles Bezahlen (Anbieter A)", first.Description);
            Assert.AreEqual(10m, loaded.ThirdPartyPayments[1].Amount);
        } // !ThirdPartyPaymentsSurviveTheRoundtrip()


        [TestMethod]
        public void PrepaidPaymentIsWrittenBetweenPaymentTermsAndTaxTotal()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create()));
            XmlNamespaceManager ns = _ns(doc);

            XmlNodeList payments = doc.SelectNodes("/*/cac:PrepaidPayment", ns);
            Assert.AreEqual(2, payments.Count);
            Assert.AreEqual("EUR", payments[0].SelectSingleNode("cbc:PaidAmount/@currencyID", ns)?.Value);
            Assert.AreEqual("19.96", payments[0].SelectSingleNode("cbc:PaidAmount", ns)?.InnerText);
            Assert.IsNull(payments[0].SelectSingleNode("preceding-sibling::cac:TaxTotal | preceding-sibling::cac:AllowanceCharge", ns));
            Assert.IsNull(payments[0].SelectSingleNode("following-sibling::cac:PaymentTerms | following-sibling::cac:PaymentMeans", ns));
        } // !PrepaidPaymentIsWrittenBetweenPaymentTermsAndTaxTotal()


        [TestMethod]
        public void CreditNotesAndCiiHaveNoThirdPartyPayments()
        {
            // UBL CreditNote has no PrepaidPayment, XRechnung defines no CII binding for BG-DEX-09
            XmlDocument creditNote = new XmlDocument();
            creditNote.Load(_save(_create(InvoiceType.CreditNote)));
            Assert.IsNull(creditNote.SelectSingleNode("//cac:PrepaidPayment", _ns(creditNote)));

            XmlDocument cii = new XmlDocument();
            cii.Load(_save(_create(), ZUGFeRDFormats.CII));
            Assert.IsFalse(cii.OuterXml.Contains("PrepaidPayment"));
            Assert.IsFalse(cii.OuterXml.Contains("MobilesBezahlen"));
        } // !CreditNotesAndCiiHaveNoThirdPartyPayments()
    }
}
