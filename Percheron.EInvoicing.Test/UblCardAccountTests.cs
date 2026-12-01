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
using System.Xml.Linq;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// UBL cac:CardAccount requires cbc:NetworkID (no EN 16931 business term). See docs/validation/baseline.md, finding 6.
    /// </summary>
    [TestClass]
    public class UblCardAccountTests : TestBase
    {
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";


        [TestMethod]
        public void NetworkIdFallsBackToKositPlaceholder()
        {
            XDocument doc = _SaveUbl(_CreateInvoiceWithCard(networkId: null));

            XElement card = doc.Descendants(Cac + "CardAccount").Single();
            CollectionAssert.AreEqual(new[] { "PrimaryAccountNumberID", "NetworkID", "HolderName" },
                                      card.Elements().Select(e => e.Name.LocalName).ToArray(), "UBL CardAccountType sequence");
            Assert.AreEqual("mapped-from-cii", card.Element(Cbc + "NetworkID")?.Value);
        } // !NetworkIdFallsBackToKositPlaceholder()


        [TestMethod]
        public void NetworkIdSurvivesRoundtrip()
        {
            XDocument doc = _SaveUbl(_CreateInvoiceWithCard(networkId: "VISA"));
            Assert.AreEqual("VISA", doc.Descendants(Cac + "CardAccount").Single().Element(Cbc + "NetworkID")?.Value);

            using MemoryStream stream = new MemoryStream();
            doc.Save(stream);
            stream.Seek(0, SeekOrigin.Begin);
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(stream);

            Assert.AreEqual("41234", loaded.PaymentMeans.FinancialCard.Id);
            Assert.AreEqual("VISA", loaded.PaymentMeans.FinancialCard.NetworkId);
            Assert.AreEqual("Max Mustermann", loaded.PaymentMeans.FinancialCard.CardholderName);
        } // !NetworkIdSurvivesRoundtrip()


        private static InvoiceDescriptor _CreateInvoiceWithCard(string? networkId)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.CreditorBankAccounts.Clear();
            desc.PaymentMeans = new PaymentMeans
            {
                TypeCode = PaymentMeansTypeCodes.BankCard,
                FinancialCard = new FinancialCard { Id = "41234", CardholderName = "Max Mustermann", NetworkId = networkId }
            };
            return desc;
        } // !_CreateInvoiceWithCard()


        private static XDocument _SaveUbl(InvoiceDescriptor desc)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            stream.Seek(0, SeekOrigin.Begin);
            return XDocument.Load(stream);
        } // !_SaveUbl()
    }
}
