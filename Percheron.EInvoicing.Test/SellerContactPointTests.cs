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
using System.Xml;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// CII-SR-465: the seller contact point (BT-41) is either PersonName or DepartmentName, never both.
    /// </summary>
    [TestClass]
    public class SellerContactPointTests : TestBase
    {
        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20, Profile.Comfort)]
        [DataRow(ZUGFeRDVersion.Version20, Profile.Extended)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.Comfort)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.Extended)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.XRechnung)]
        public void SellerContactWritesOnlyPersonNameWhenBothAreSet(ZUGFeRDVersion version, Profile profile)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SetSellerContact(name: "Max Mustermann", orgunit: "Einkauf", emailAddress: "max@example.com", phoneno: "+49 1");
            desc.SetBuyerContact(name: "Erika Musterfrau", orgunit: "Buchhaltung", emailAddress: "erika@example.com", phoneno: "+49 2");

            XmlNamespaceManager ns;
            XmlDocument doc = _save(desc, version, profile, out ns);

            Assert.AreEqual("Max Mustermann", doc.SelectSingleNode("//ram:SellerTradeParty/ram:DefinedTradeContact/ram:PersonName", ns)?.InnerText);
            Assert.IsNull(doc.SelectSingleNode("//ram:SellerTradeParty/ram:DefinedTradeContact/ram:DepartmentName", ns));

            // the buyer is not affected
            Assert.AreEqual("Buchhaltung", doc.SelectSingleNode("//ram:BuyerTradeParty/ram:DefinedTradeContact/ram:DepartmentName", ns)?.InnerText);
        } // !SellerContactWritesOnlyPersonNameWhenBothAreSet()


        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20)]
        [DataRow(ZUGFeRDVersion.Version23)]
        public void SellerContactWritesDepartmentNameWithoutPersonName(ZUGFeRDVersion version)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SetSellerContact(name: null, orgunit: "Einkauf", emailAddress: "einkauf@example.com", phoneno: "+49 1");

            XmlNamespaceManager ns;
            XmlDocument doc = _save(desc, version, Profile.Comfort, out ns);

            Assert.IsNull(doc.SelectSingleNode("//ram:SellerTradeParty/ram:DefinedTradeContact/ram:PersonName", ns));
            Assert.AreEqual("Einkauf", doc.SelectSingleNode("//ram:SellerTradeParty/ram:DefinedTradeContact/ram:DepartmentName", ns)?.InnerText);
        } // !SellerContactWritesDepartmentNameWithoutPersonName()


        private static XmlDocument _save(InvoiceDescriptor desc, ZUGFeRDVersion version, Profile profile, out XmlNamespaceManager ns)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile);
            stream.Seek(0, SeekOrigin.Begin);

            XmlDocument doc = new XmlDocument();
            doc.Load(stream);
            ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");
            return doc;
        } // !_save()
    }
}
