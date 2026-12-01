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
using System.Text;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 7a: unit codes come from the generated QuantityCodes (full Rec 20/21 list, tools/codelists).
    /// </summary>
    [TestClass]
    public class QuantityCodeTests : TestBase
    {
        private static InvoiceDescriptor _roundtrip(InvoiceDescriptor desc, ZUGFeRDVersion version, Profile profile, string replace = null, string with = null)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile);
            string xml = Encoding.UTF8.GetString(stream.ToArray());
            if (replace != null)
            {
                xml = xml.Replace(replace, with);
            }
            return InvoiceDescriptor.Load(new MemoryStream(Encoding.UTF8.GetBytes(xml)));
        } // !_roundtrip()


        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20)]
        [DataRow(ZUGFeRDVersion.Version23)]
        public void CodesFromTheFullListSurviveTheRoundtrip(ZUGFeRDVersion version)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems[0].UnitCode = QuantityCodes.MTS; // metre per second, not in the former hand-written list

            InvoiceDescriptor loaded = _roundtrip(desc, version, Profile.Extended);
            Assert.AreEqual(QuantityCodes.MTS, loaded.TradeLineItems[0].UnitCode);
        } // !CodesFromTheFullListSurviveTheRoundtrip()


        [TestMethod]
        [DataRow("CT", QuantityCodes.XCT)]
        [DataRow("BO", QuantityCodes.XBO)]
        [DataRow("BC", QuantityCodes.XBC)]
        [DataRow("XCT", QuantityCodes.XCT)]
        public void Zugferd20PackageUnitCodesAreRead(string code, QuantityCodes expected)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems[0].PackageQuantity = 6;
            desc.TradeLineItems[0].PackageUnitCode = QuantityCodes.XCT;

            // ZUGFeRD 2.0 documents use the Rec 21 codes without the X prefix
            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version20, Profile.Extended, "unitCode=\"XCT\"", "unitCode=\"" + code + "\"");
            Assert.AreEqual(6m, loaded.TradeLineItems[0].PackageQuantity);
            Assert.AreEqual(expected, loaded.TradeLineItems[0].PackageUnitCode);
        } // !Zugferd20PackageUnitCodesAreRead()


        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20)]
        [DataRow(ZUGFeRDVersion.Version23)]
        public void UnknownNumericCodeIsNotMappedToARandomMember(ZUGFeRDVersion version)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems.ForEach(i => i.UnitCode = QuantityCodes.H87);

            InvoiceDescriptor loaded = _roundtrip(desc, version, Profile.Comfort, "unitCode=\"H87\"", "unitCode=\"999\"");
            Assert.IsNull(loaded.TradeLineItems[0].UnitCode);
        } // !UnknownNumericCodeIsNotMappedToARandomMember()


        [TestMethod]
        public void ExistingMembersKeepTheirValues()
        {
            // values are part of the public API (PublicAPI.Shipped.txt), the generator must never change them
            Assert.AreEqual(6, (int)QuantityCodes.C62);
            Assert.AreEqual(23, (int)QuantityCodes.H87);
            Assert.AreEqual(80, (int)QuantityCodes.XBO);
        } // !ExistingMembersKeepTheirValues()


        [TestMethod]
        public void MembersWithDigitPrefixUseTheOfficialCode()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems[0].UnitCode = QuantityCodes._10; // "group"

            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version23, Profile.Comfort);
            Assert.AreEqual(QuantityCodes._10, loaded.TradeLineItems[0].UnitCode);
        } // !MembersWithDigitPrefixUseTheOfficialCode()
    }
}
