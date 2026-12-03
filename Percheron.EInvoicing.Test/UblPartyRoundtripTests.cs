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
using System.IO;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 22 (parties): the UBL writer did not write the payee (BG-10) and dropped a seller GLN (BT-29).
    /// </summary>
    [TestClass]
    public class UblPartyRoundtripTests : TestBase
    {
        private static InvoiceDescriptor _roundtrip(InvoiceDescriptor desc)
        {
            using MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            ms.Position = 0;
            return InvoiceDescriptor.Load(ms);
        } // !_roundtrip()


        [TestMethod]
        public void PayeeSurvivesTheRoundtrip()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Payee = new Party
            {
                Name = "Factoring AG",                                                    // BT-59
                ID = new GlobalID(null, "PAYEE-74"),                                      // BT-60
                SpecifiedLegalOrganization = new LegalOrganization(GlobalIDSchemeIdentifiers.GLN, "4000001987658", "Factoring AG") // BT-61
            };

            InvoiceDescriptor loaded = _roundtrip(desc);
            Assert.IsNotNull(loaded.Payee);
            Assert.AreEqual("Factoring AG", loaded.Payee.Name);
            Assert.AreEqual("PAYEE-74", loaded.Payee.ID.ID);
            Assert.AreEqual("4000001987658", loaded.Payee.SpecifiedLegalOrganization.ID.ID);
            Assert.AreEqual(GlobalIDSchemeIdentifiers.GLN, loaded.Payee.SpecifiedLegalOrganization.ID.SchemeID);
        } // !PayeeSurvivesTheRoundtrip()


        [TestMethod]
        public void SellerIdentifierAndGlnSurviveTheRoundtrip()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice(); // seller GLN 4000001123452
            desc.Seller.ID = new GlobalID(null, "SELLER-1");
            desc.SetPaymentMeans(PaymentMeansTypeCodes.SEPADirectDebit, "Lastschrift", "DE98ZZZ09999999999", "REF A-123");

            InvoiceDescriptor loaded = _roundtrip(desc);
            Assert.AreEqual("SELLER-1", loaded.Seller.ID.ID);
            Assert.AreEqual("4000001123452", loaded.Seller.GlobalID.ID);
            Assert.AreEqual(GlobalIDSchemeIdentifiers.GLN, loaded.Seller.GlobalID.SchemeID);
            // the SEPA creditor identifier (BT-90) is not taken as party identifier
            Assert.AreEqual("DE98ZZZ09999999999", loaded.PaymentMeans.SEPACreditorIdentifier);
        } // !SellerIdentifierAndGlnSurviveTheRoundtrip()
    }
}
