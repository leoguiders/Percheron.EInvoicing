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
    /// UBL single cases from docs/validation/baseline.md, finding 10.
    /// </summary>
    [TestClass]
    public class UblSingleCaseTests : TestBase
    {
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";


        [TestMethod]
        public void AllowanceChargeWithoutBaseAmountKeepsItAbsent()
        {
            // UBL input without cbc:BaseAmount (BT-100) must not come back with BaseAmount 0.00,
            // which requires a percentage (PEPPOL-EN16931-R042)
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.AddTradeCharge(null, CurrencyCodes.EUR, 25m, "Lieferpauschale", TaxTypes.VAT, TaxCategoryCodes.S, 19m);

            InvoiceDescriptor loaded = _Load(_SaveUbl(desc));
            TradeCharge charge = loaded.GetTradeCharges().Single(c => c.Reason == "Lieferpauschale");
            Assert.IsNull(charge.BasisAmount, "absent BaseAmount must stay absent");

            XElement written = _SaveUbl(loaded).Root!.Elements(Cac + "AllowanceCharge")
                .Single(e => e.Element(Cbc + "AllowanceChargeReason")?.Value == "Lieferpauschale");
            Assert.IsNull(written.Element(Cbc + "BaseAmount"));
        } // !AllowanceChargeWithoutBaseAmountKeepsItAbsent()


        [TestMethod]
        public void EveryItemClassificationGetsItsOwnCommodityClassification()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            TradeLineItem line = desc.GetTradeLineItems().First();
            line.AddDesignatedProductClassification(DesignatedProductClassificationClassCodes.IB, "88", "0721-880X");
            line.AddDesignatedProductClassification(DesignatedProductClassificationClassCodes.IB, "88", "0721-880XYZ");

            XDocument doc = _SaveUbl(desc);

            List<XElement> classifications = doc.Descendants(Cac + "InvoiceLine").First().Descendants(Cac + "CommodityClassification").ToList();
            Assert.HasCount(2, classifications);
            Assert.IsTrue(classifications.All(c => c.Elements(Cbc + "ItemClassificationCode").Count() == 1),
                          "UBL CommodityClassification holds at most one ItemClassificationCode");

            List<string> codes = _Load(doc).GetTradeLineItems().First().GetDesignatedProductClassifications().Select(c => c.ClassCode).ToList();
            CollectionAssert.AreEquivalent(new[] { "0721-880X", "0721-880XYZ" }, codes);
        } // !EveryItemClassificationGetsItsOwnCommodityClassification()


        private static XDocument _SaveUbl(InvoiceDescriptor desc)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            stream.Seek(0, SeekOrigin.Begin);
            return XDocument.Load(stream);
        } // !_SaveUbl()


        private static InvoiceDescriptor _Load(XDocument doc)
        {
            using MemoryStream stream = new MemoryStream();
            doc.Save(stream);
            stream.Seek(0, SeekOrigin.Begin);
            return InvoiceDescriptor.Load(stream);
        } // !_Load()
    }
}
