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
using System.Linq;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 19: XRechnung CVD (Clean Vehicles Directive) invoices were written as standard XRechnung and lost the
    /// vehicle category (item classification with scheme CVD), so the CVD rules (BR-DE-CVD-*) were no longer applied.
    /// </summary>
    [TestClass]
    public class XRechnungCvdTests : TestBase
    {
        private const string Cvd = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0#compliant#urn:xeinkauf.de:kosit:xrechnung:cvd_0.9";


        private static InvoiceDescriptor _createCvd()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SpecificationIdentifier = Cvd;
            desc.SetContractReferencedDocument("VERTRAG-2026-07", null); // BT-12, BR-DE-CVD-01
            desc.AddAdditionalReferencedDocument("LOS-3", AdditionalReferencedDocumentTypeCode.PriceSalesCatalogueResponse); // BT-17, BR-DE-CVD-02

            TradeLineItem bus = desc.TradeLineItems[0];
            bus.AddDesignatedProductClassification(DesignatedProductClassificationClassCodes.CVD, null, "M2"); // BT-158, BR-DE-CVD-04
            bus.ApplicableProductCharacteristics.Add(new ApplicableProductCharacteristic { Description = "cva", Value = "clean" }); // BT-160/161, BR-DE-CVD-05
            return desc;
        } // !_createCvd()


        [TestMethod]
        [DataRow(ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDFormats.UBL)]
        public void CvdInvoiceSurvivesTheRoundtrip(ZUGFeRDFormats format)
        {
            MemoryStream ms = new MemoryStream();
            _createCvd().Save(ms, ZUGFeRDVersion.Version23, Profile.XRechnung, format);
            ms.Position = 0;
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(ms);

            Assert.AreEqual(Cvd, loaded.SpecificationIdentifier);
            Assert.AreEqual("VERTRAG-2026-07", loaded.ContractReferencedDocument?.ID);
            Assert.AreEqual("LOS-3", loaded.AdditionalReferencedDocuments.Single(d => d.TypeCode == AdditionalReferencedDocumentTypeCode.PriceSalesCatalogueResponse).ID);

            TradeLineItem bus = loaded.TradeLineItems[0];
            DesignatedProductClassification category = bus.GetDesignatedProductClassifications().Single(c => c.ListID == DesignatedProductClassificationClassCodes.CVD);
            Assert.AreEqual("M2", category.ClassCode);
            Assert.AreEqual("clean", bus.ApplicableProductCharacteristics.Single(c => c.Description == "cva").Value);
        } // !CvdInvoiceSurvivesTheRoundtrip()
    }
}
