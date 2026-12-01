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
using System.Globalization;
using System.Xml.Linq;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// UBL price details: net price (BT-146) = gross price (BT-148) - price discount (BT-147), PEPPOL-EN16931-R046.
    /// See docs/validation/baseline.md, finding 14.
    /// </summary>
    [TestClass]
    public class UblNetPriceTests : TestBase
    {
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";


        [TestMethod]
        public void GrossPriceIsNotRoundedBelowNetPricePrecision()
        {
            // values of the KoSIT test invoice 01.02_comprehensive_test_ubl
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            TradeLineItem line = desc.GetTradeLineItems().First();
            line.NetUnitPrice = 158.125m;
            line.GrossUnitPrice = 168.125m;
            line.AddTradeAllowance(CurrencyCodes.EUR, 168.125m, 10m, "Rabatt");

            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            stream.Seek(0, SeekOrigin.Begin);
            XDocument doc = XDocument.Load(stream);

            XElement price = doc.Descendants(Cac + "InvoiceLine").First().Element(Cac + "Price")!;
            decimal net = _Value(price.Element(Cbc + "PriceAmount"));
            decimal discount = _Value(price.Element(Cac + "AllowanceCharge")?.Element(Cbc + "Amount"));
            decimal gross = _Value(price.Element(Cac + "AllowanceCharge")?.Element(Cbc + "BaseAmount"));

            Assert.AreEqual(168.125m, gross);
            Assert.AreEqual(gross - discount, net, "PEPPOL-EN16931-R046");
        } // !GrossPriceIsNotRoundedBelowNetPricePrecision()


        private static decimal _Value(XElement? element)
        {
            Assert.IsNotNull(element);
            return decimal.Parse(element.Value, CultureInfo.InvariantCulture);
        } // !_Value()
    }
}
