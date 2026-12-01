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
    /// Seller tax representative (BG-11) in UBL: name (BT-62) in cac:PartyName, VAT identifier (BT-63) in
    /// cac:PartyTaxScheme, no PartyLegalEntity/Contact (UBL-CR-335/336). See docs/validation/baseline.md, finding 11.
    /// </summary>
    [TestClass]
    public class UblTaxRepresentativeTests : TestBase
    {
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";


        [TestMethod]
        public void TaxRepresentativeIsWrittenPerUblBinding()
        {
            XDocument doc = _Save(_CreateInvoiceWithTaxRepresentative());

            XElement rep = doc.Descendants(Cac + "TaxRepresentativeParty").Single();
            Assert.AreEqual("Steuervertreter GmbH", rep.Element(Cac + "PartyName")?.Element(Cbc + "Name")?.Value);
            Assert.AreEqual("DE987654321", rep.Element(Cac + "PartyTaxScheme")?.Element(Cbc + "CompanyID")?.Value);
            Assert.AreEqual("VAT", rep.Element(Cac + "PartyTaxScheme")?.Element(Cac + "TaxScheme")?.Element(Cbc + "ID")?.Value);
            Assert.IsNull(rep.Element(Cac + "PartyLegalEntity"), "UBL-CR-335");
            Assert.IsNull(rep.Element(Cac + "Contact"), "UBL-CR-336");
        } // !TaxRepresentativeIsWrittenPerUblBinding()


        [TestMethod]
        public void TaxRepresentativeSurvivesRoundtrip()
        {
            XDocument doc = _Save(_CreateInvoiceWithTaxRepresentative());

            using MemoryStream stream = new MemoryStream();
            doc.Save(stream);
            stream.Seek(0, SeekOrigin.Begin);
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(stream);

            Assert.IsNotNull(loaded.SellerTaxRepresentative);
            Assert.AreEqual("Steuervertreter GmbH", loaded.SellerTaxRepresentative.Name);
            Assert.AreEqual("Wien", loaded.SellerTaxRepresentative.City);
            Assert.AreEqual(CountryCodes.AT, loaded.SellerTaxRepresentative.Country);
            TaxRegistration registration = loaded.SellerTaxRepresentativeTaxRegistration.Single();
            Assert.AreEqual("DE987654321", registration.No);
            Assert.AreEqual(TaxRegistrationSchemeID.VA, registration.SchemeID);
        } // !TaxRepresentativeSurvivesRoundtrip()


        private static InvoiceDescriptor _CreateInvoiceWithTaxRepresentative()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SellerTaxRepresentative = new Party
            {
                Name = "Steuervertreter GmbH",
                Street = "Ring 1",
                City = "Wien",
                Postcode = "1010",
                Country = CountryCodes.AT
            };
            desc.AddSellerTaxRepresentativeTaxRegistration("DE987654321", TaxRegistrationSchemeID.VA);
            return desc;
        } // !_CreateInvoiceWithTaxRepresentative()


        private static XDocument _Save(InvoiceDescriptor desc)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            stream.Seek(0, SeekOrigin.Begin);
            return XDocument.Load(stream);
        } // !_Save()
    }
}
