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
    /// UBL addresses: element order of cac:Address/cac:PostalAddress per the UBL 2.1 schema
    /// (docs/validation/baseline.md, finding 2) mapping of the delivery address lines and no empty address elements.
    /// </summary>
    [TestClass]
    public class UblAddressTests : TestBase
    {
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

        /// <summary>Order of the address children in the UBL 2.1 AddressType sequence (subset used by EN 16931).</summary>
        private static readonly string[] UblAddressOrder =
        {
            "StreetName", "AdditionalStreetName", "CityName", "PostalZone", "CountrySubentity", "AddressLine", "Country"
        };


        [TestMethod]
        public void PartyAddressFollowsSchemaOrder()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Buyer.Street2 = "Gebäude B";
            desc.Buyer.AddressLine3 = "3. Etage";
            desc.Buyer.CountrySubdivisionName = "Bayern";

            XDocument doc = _SaveUbl(desc);

            XElement address = doc.Descendants(Cac + "AccountingCustomerParty").Single().Descendants(Cac + "PostalAddress").Single();
            _AssertSchemaOrder(address);
            Assert.AreEqual("3. Etage", address.Element(Cac + "AddressLine")?.Element(Cbc + "Line")?.Value);
        } // !PartyAddressFollowsSchemaOrder()


        [TestMethod]
        public void DeliveryAddressFollowsSchemaOrderAndKeepsAllLines()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.ShipTo = new Party
            {
                Name = "Lager Süd",
                Street = "Lagerstraße 1",
                Street2 = "Tor 3",
                AddressLine3 = "Rampe 7",
                City = "Augsburg",
                Postcode = "86150",
                CountrySubdivisionName = "Bayern",
                Country = CountryCodes.DE
            };

            XDocument doc = _SaveUbl(desc);

            XElement address = doc.Descendants(Cac + "DeliveryLocation").Single().Element(Cac + "Address")!;
            _AssertSchemaOrder(address);
            Assert.AreEqual("Tor 3", address.Element(Cbc + "AdditionalStreetName")?.Value);
            Assert.AreEqual("Rampe 7", address.Element(Cac + "AddressLine")?.Element(Cbc + "Line")?.Value);

            using MemoryStream stream = new MemoryStream();
            doc.Save(stream);
            stream.Seek(0, SeekOrigin.Begin);
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(stream);
            Assert.AreEqual("Lagerstraße 1", loaded.ShipTo.Street);
            Assert.AreEqual("Tor 3", loaded.ShipTo.Street2);
            Assert.AreEqual("Rampe 7", loaded.ShipTo.AddressLine3);
        } // !DeliveryAddressFollowsSchemaOrderAndKeepsAllLines()


        [TestMethod]
        public void MissingCityAndPostcodeAreNotWrittenAsEmptyElements()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Buyer.City = null;
            desc.Buyer.Postcode = "";

            XDocument doc = _SaveUbl(desc);

            XElement address = doc.Descendants(Cac + "AccountingCustomerParty").Single().Descendants(Cac + "PostalAddress").Single();
            Assert.IsNull(address.Element(Cbc + "CityName"));
            Assert.IsNull(address.Element(Cbc + "PostalZone"));
        } // !MissingCityAndPostcodeAreNotWrittenAsEmptyElements()


        private static XDocument _SaveUbl(InvoiceDescriptor desc)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            stream.Seek(0, SeekOrigin.Begin);
            return XDocument.Load(stream);
        } // !_SaveUbl()


        private static void _AssertSchemaOrder(XElement address)
        {
            List<string> names = address.Elements().Select(e => e.Name.LocalName).ToList();
            List<int> positions = names.Select(n => Array.IndexOf(UblAddressOrder, n)).ToList();
            Assert.IsFalse(positions.Contains(-1), "unexpected element in address: " + String.Join(", ", names));
            CollectionAssert.AreEqual(positions.OrderBy(p => p).ToList(), positions, "address elements out of schema order: " + String.Join(", ", names));
        } // !_AssertSchemaOrder()
    }
}
