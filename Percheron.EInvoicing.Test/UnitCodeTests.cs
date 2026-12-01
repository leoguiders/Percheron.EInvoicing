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
    /// A missing unit of measure must not be written as unitCode="" (BR-CL-23).
    /// See docs/validation/baseline.md, finding 7.
    /// </summary>
    [TestClass]
    public class UnitCodeTests : TestBase
    {
        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20, Profile.Comfort, ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.Comfort, ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL)]
        public void MissingUnitCodeIsNotWrittenAsEmptyAttribute(ZUGFeRDVersion version, Profile profile, ZUGFeRDFormats format)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            TradeLineItem line = desc.GetTradeLineItems().First();
            line.UnitCode = null;
            line.NetQuantity = 1m; // BT-149 base quantity carries a unitCode attribute as well

            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile, format);
            stream.Seek(0, SeekOrigin.Begin);
            XDocument doc = XDocument.Load(stream);

            List<string> empty = doc.Descendants()
                .Where(e => e.Attribute("unitCode") is XAttribute a && String.IsNullOrWhiteSpace(a.Value))
                .Select(e => e.Name.LocalName)
                .ToList();
            Assert.IsEmpty(empty, "empty unitCode on: " + String.Join(", ", empty));
        } // !MissingUnitCodeIsNotWrittenAsEmptyAttribute()
    }
}
