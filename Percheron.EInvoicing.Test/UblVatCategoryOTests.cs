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
    /// VAT category "O" (not subject to VAT) in UBL: no rate on lines and document level allowances/charges
    /// (BR-O-05/06/07), but a rate in the VAT breakdown (BR-DE-14). See docs/validation/baseline.md, finding 9.
    /// </summary>
    [TestClass]
    public class UblVatCategoryOTests : TestBase
    {
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";


        [TestMethod]
        public void RatesFollowTheCategoryORules()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            foreach (TradeLineItem line in desc.GetTradeLineItems())
            {
                line.TaxCategoryCode = TaxCategoryCodes.O;
                line.TaxPercent = 0m;
            }
            desc.Taxes.Clear();
            desc.AddApplicableTradeTax(basisAmount: 473m, percent: 0m, taxAmount: 0m, typeCode: TaxTypes.VAT,
                                       categoryCode: TaxCategoryCodes.O, exemptionReason: "als gemeinnützig anerkannt");
            desc.AddTradeAllowance(null, CurrencyCodes.EUR, 10m, null, "Rabatt", TaxTypes.VAT, TaxCategoryCodes.O, 0m);

            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            stream.Seek(0, SeekOrigin.Begin);
            XDocument doc = XDocument.Load(stream);

            foreach (XElement category in doc.Descendants(Cac + "ClassifiedTaxCategory"))
            {
                Assert.IsNull(category.Element(Cbc + "Percent"), "BR-O-05: no rate on invoice lines");
            }
            XElement allowanceCategory = doc.Root!.Elements(Cac + "AllowanceCharge").Single().Element(Cac + "TaxCategory")!;
            Assert.IsNull(allowanceCategory.Element(Cbc + "Percent"), "BR-O-06: no rate on document level allowances");

            XElement breakdown = doc.Descendants(Cac + "TaxSubtotal").Single().Element(Cac + "TaxCategory")!;
            Assert.AreEqual("O", breakdown.Element(Cbc + "ID")?.Value);
            Assert.AreEqual("0.00", breakdown.Element(Cbc + "Percent")?.Value, "BR-DE-14: rate in the VAT breakdown");
        } // !RatesFollowTheCategoryORules()
    }
}
