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

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Codes added by the code list generator (tools/codelists) survive a write/read roundtrip.
    /// </summary>
    [TestClass]
    public class GeneratedCodeListTests : TestBase
    {
        private static InvoiceDescriptor _roundtrip(InvoiceDescriptor desc, ZUGFeRDVersion version, Profile profile, ZUGFeRDFormats format = ZUGFeRDFormats.CII)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile, format);
            stream.Position = 0;
            return InvoiceDescriptor.Load(stream);
        } // !_roundtrip()


        [TestMethod]
        [DataRow(ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDFormats.UBL)]
        public void NewCurrencyAndDocumentTypeSurviveTheRoundtrip(ZUGFeRDFormats format)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Currency = CurrencyCodes.CNH; // offshore yuan, new in the EN 16931 code lists v16
            if (format == ZUGFeRDFormats.CII)
            {
                desc.Type = InvoiceType.CustomsInvoice; // 935, not allowed in XRechnung (BR-DE-17)
            }

            Profile profile = format == ZUGFeRDFormats.UBL ? Profile.XRechnung : Profile.Comfort; // UBL is only written for XRechnung
            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version23, profile, format);
            Assert.AreEqual(CurrencyCodes.CNH, loaded.Currency);
            Assert.AreEqual(format == ZUGFeRDFormats.CII ? InvoiceType.CustomsInvoice : InvoiceType.Invoice, loaded.Type);
        } // !NewCurrencyAndDocumentTypeSurviveTheRoundtrip()


        [TestMethod]
        public void SubjectCodesFromTheFullListSurviveTheRoundtrip()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Notes.Clear();
            desc.AddNote("Goods item description", SubjectCodes.AAA);

            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version23, Profile.Comfort);
            Assert.AreEqual(SubjectCodes.AAA, loaded.Notes.Single().SubjectCode);
        } // !SubjectCodesFromTheFullListSurviveTheRoundtrip()


        [TestMethod]
        public void NewExemptionReasonSurvivesTheRoundtrip()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            Tax tax = desc.Taxes.First();
            tax.CategoryCode = TaxCategoryCodes.E;
            tax.Percent = 0;
            tax.ExemptionReason = "Exempt";
            tax.ExemptionReasonCode = TaxExemptionReasonCodes.VATEX_EU_135_1;

            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version23, Profile.Comfort);
            Assert.AreEqual(TaxExemptionReasonCodes.VATEX_EU_135_1, loaded.Taxes.First().ExemptionReasonCode);
        } // !NewExemptionReasonSurvivesTheRoundtrip()


        [TestMethod]
        public void TaxTypeSttSurvivesTheRoundtripAndSitIsObsolete()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems.ForEach(i => i.TaxType = TaxTypes.STT); // state/provincial sales tax, EXTENDED only

            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version23, Profile.Extended);
            Assert.AreEqual(TaxTypes.STT, loaded.TradeLineItems[0].TaxType);

            // SIT is not a UNTDID 5153 code (misspelt STT), kept for compatibility
            Assert.IsNotNull(typeof(TaxTypes).GetField(nameof(TaxTypes.STT)));
            Assert.IsNotNull(typeof(TaxTypes).GetField("SIT").GetCustomAttributes(typeof(System.ObsoleteAttribute), false).SingleOrDefault());
        } // !TaxTypeSttSurvivesTheRoundtripAndSitIsObsolete()


        [TestMethod]
        public void LineStatusCodesFromFacturXListSurviveTheRoundtrip()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.TradeLineItems[0].SetLineStatus(LineStatusCodes.Observe, LineStatusReasonCodes.DETAIL); // new UNTDID 1229 code

            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version23, Profile.Extended);
            Assert.AreEqual(LineStatusCodes.Observe, loaded.TradeLineItems[0].AssociatedDocument.LineStatusCode);

            // Unknown = 0 is a deliberate extra member, not an obsolete code
            Assert.IsFalse(typeof(LineStatusCodes).GetField(nameof(LineStatusCodes.Unknown)).GetCustomAttributes(typeof(System.ObsoleteAttribute), false).Any());
        } // !LineStatusCodesFromFacturXListSurviveTheRoundtrip()


        [TestMethod]
        public void CodeListV17bCodesSurviveTheRoundtrip()
        {
            // EN 16931 code lists v17b (ZUGFeRD 2.5.2): XCG new, ANG/BGN dropped, new ICD and EAS codes
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Currency = CurrencyCodes.XCG;
            desc.SetSellerElectronicAddress("SK2020123456", ElectronicAddressSchemeIdentifiers.TaxIdentificationNumberDiSlovakia);
            desc.Seller.GlobalID = new GlobalID(GlobalIDSchemeIdentifiers.Icd0247, "4711");

            InvoiceDescriptor loaded = _roundtrip(desc, ZUGFeRDVersion.Version23, Profile.Extended);
            Assert.AreEqual(CurrencyCodes.XCG, loaded.Currency);
            Assert.AreEqual(ElectronicAddressSchemeIdentifiers.TaxIdentificationNumberDiSlovakia, loaded.SellerElectronicAddress.ElectronicAddressSchemeID);
            Assert.AreEqual(GlobalIDSchemeIdentifiers.Icd0247, loaded.Seller.GlobalID.SchemeID);

            Assert.IsTrue(typeof(CurrencyCodes).GetField("ANG").GetCustomAttributes(typeof(System.ObsoleteAttribute), false).Any());
            Assert.IsTrue(typeof(CurrencyCodes).GetField("BGN").GetCustomAttributes(typeof(System.ObsoleteAttribute), false).Any());
        } // !CodeListV17bCodesSurviveTheRoundtrip()


        [TestMethod]
        public void ExistingMembersKeepTheirValues()
        {
            // values are part of the public API (PublicAPI.Shipped.txt), the generator must never change them
            Assert.AreEqual(47, (int)CurrencyCodes.EUR);
            Assert.AreEqual(56, (int)CountryCodes.DE);
            Assert.AreEqual(86, (int)GlobalIDSchemeIdentifiers.GLN);
            Assert.AreEqual(22, (int)InvoiceType.Invoice);
            Assert.AreEqual(58, (int)PaymentMeansTypeCodes.SEPACreditTransfer);
        } // !ExistingMembersKeepTheirValues()
    }
}
