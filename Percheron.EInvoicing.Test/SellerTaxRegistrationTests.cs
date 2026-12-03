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
using System.Linq;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 21: the seller tax registration identifier (BT-32, schemeID FC) was dropped in MINIMUM, BASIC WL and BASIC,
    /// although Factur-X allows it for the seller in all profiles.
    /// </summary>
    [TestClass]
    public class SellerTaxRegistrationTests : TestBase
    {
        [TestMethod]
        [DataRow(Profile.Minimum)]
        [DataRow(Profile.BasicWL)]
        [DataRow(Profile.Basic)]
        [DataRow(Profile.Comfort)]
        [DataRow(Profile.Extended)]
        public void SellerFiscalNumberIsKeptInAllProfiles(Profile profile)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice(); // seller has FC 201/113/40209 and VA DE123456789

            using MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, profile);
            ms.Position = 0;
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(ms);

            Assert.AreEqual("201/113/40209", loaded.SellerTaxRegistration.Single(t => t.SchemeID == TaxRegistrationSchemeID.FC).No);
            Assert.AreEqual("DE123456789", loaded.SellerTaxRegistration.Single(t => t.SchemeID == TaxRegistrationSchemeID.VA).No);
        } // !SellerFiscalNumberIsKeptInAllProfiles()


        [TestMethod]
        public void BuyerFiscalNumberIsNotWritten()
        {
            // BT-48 only knows the VAT identifier; FC is not allowed for the buyer
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.AddBuyerTaxRegistration("99/999/99999", TaxRegistrationSchemeID.FC);

            using MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, Profile.Comfort);
            ms.Position = 0;
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(ms);

            Assert.IsFalse(loaded.BuyerTaxRegistration.Any(t => t.SchemeID == TaxRegistrationSchemeID.FC));
        } // !BuyerFiscalNumberIsNotWritten()
    }
}
