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
using System.Xml;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 26: the ZUGFeRD 2.0 writer and reader had no electronic addresses (seller BT-34, buyer BT-49, ship-to).
    /// </summary>
    [TestClass]
    public class Zugferd20ElectronicAddressTests : TestBase
    {
        private static MemoryStream _save(InvoiceDescriptor desc, Profile profile)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version20, profile);
            ms.Position = 0;
            return ms;
        } // !_save()


        private static InvoiceDescriptor _create()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice(); // seller and buyer electronic addresses set
            desc.ShipTo = new Party { Name = "Lager Nord", Street = "Hafenstr. 1", Postcode = "28195", City = "Bremen", Country = CountryCodes.DE };
            desc.SetShipToElectronicAddress("999999999", ElectronicAddressSchemeIdentifiers.DunsNumber);
            return desc;
        } // !_create()


        private static XmlNamespaceManager _ns(XmlDocument doc)
        {
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");
            return ns;
        } // !_ns()


        [TestMethod]
        [DataRow(Profile.Basic)]
        [DataRow(Profile.Comfort)]
        [DataRow(Profile.Extended)]
        public void ElectronicAddressesSurviveTheRoundtrip(Profile profile)
        {
            InvoiceDescriptor original = _create();
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(original, profile));

            Assert.AreEqual(original.SellerElectronicAddress.Address, loaded.SellerElectronicAddress?.Address);
            Assert.AreEqual(original.SellerElectronicAddress.ElectronicAddressSchemeID, loaded.SellerElectronicAddress.ElectronicAddressSchemeID);
            Assert.AreEqual(original.BuyerElectronicAddress.Address, loaded.BuyerElectronicAddress?.Address);
            if (profile == Profile.Extended)
            {
                Assert.AreEqual("999999999", loaded.ShipToElectronicAddress?.Address);
            }
            else
            {
                Assert.IsNull(loaded.ShipToElectronicAddress);
            }
        } // !ElectronicAddressesSurviveTheRoundtrip()


        [TestMethod]
        public void ElectronicAddressFollowsThePostalAddress()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(), Profile.Comfort));
            XmlNode uri = doc.SelectSingleNode("//ram:SellerTradeParty/ram:URIUniversalCommunication", _ns(doc));
            Assert.IsNotNull(uri);
            Assert.IsNotNull(uri.SelectSingleNode("preceding-sibling::ram:PostalTradeAddress", _ns(doc)));
            Assert.IsNull(uri.SelectSingleNode("preceding-sibling::ram:SpecifiedTaxRegistration", _ns(doc)));
        } // !ElectronicAddressFollowsThePostalAddress()


        [TestMethod]
        public void NoElectronicAddressInMinimum()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(), Profile.Minimum));
            Assert.IsNull(doc.SelectSingleNode("//ram:URIUniversalCommunication", _ns(doc)));
        } // !NoElectronicAddressInMinimum()
    }
}
