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
    /// Finding 20: the CII writer dropped gross prices (BT-148) without price discount in EN16931 and XRechnung.
    /// </summary>
    [TestClass]
    public class GrossPriceRoundtripTests : TestBase
    {
        private static InvoiceDescriptor _roundtrip(decimal netPrice, decimal grossPrice, Profile profile)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems.Clear();
            desc.AddTradeLineItem("Test", netPrice, QuantityCodes.C62, "Test", 1, grossPrice, 1);

            using MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, profile);
            ms.Position = 0;
            return InvoiceDescriptor.Load(ms);
        } // !_roundtrip()


        [TestMethod]
        public void Comfort_GrossPriceWithoutDiscountIsKept()
        {
            // like the official EN16931 samples: gross price differs from the net price, no price discount
            InvoiceDescriptor loaded = _roundtrip(100m, 1000m, Profile.Comfort);
            Assert.AreEqual(1000m, loaded.TradeLineItems[0].GrossUnitPrice);
        } // !Comfort_GrossPriceWithoutDiscountIsKept()


        [TestMethod]
        [DataRow(Profile.Comfort)]
        [DataRow(Profile.XRechnung)]
        public void GrossPriceEqualToNetPriceIsKept(Profile profile)
        {
            InvoiceDescriptor loaded = _roundtrip(10m, 10m, profile);
            Assert.AreEqual(10m, loaded.TradeLineItems[0].GrossUnitPrice);
        } // !GrossPriceEqualToNetPriceIsKept()


        [TestMethod]
        public void XRechnung_InconsistentGrossPriceIsStillDropped()
        {
            // PEPPOL-EN16931-R046: net price = gross price - price discount; without discount gross != net is inconsistent
            InvoiceDescriptor loaded = _roundtrip(10m, 10.1m, Profile.XRechnung);
            Assert.IsNull(loaded.TradeLineItems[0].GrossUnitPrice);
        } // !XRechnung_InconsistentGrossPriceIsStillDropped()
    }
}
