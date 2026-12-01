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
    /// Optional codes that are absent in the XML must stay absent after a roundtrip instead of becoming "0".
    /// See docs/validation/baseline.md, finding 3.
    /// </summary>
    [TestClass]
    public class AbsentCodeTests : TestBase
    {
        private static readonly XNamespace Ram = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100";
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

        // Official sample with ram:ReceivableSpecifiedTradeAccountingAccount (BT-19) without ram:TypeCode.
        private const string ExtendedSample = @"..\..\..\..\documentation\zugferd240de\Beispiele\4. EXTENDED\Abschlagsrechnung SubInvoiceLine Bsp 1\ZUGFeRD_Extended__Abschlagsrechnung_SubInvoiceLine_u_LV_Nr_.xml";


        [TestMethod]
        public void AccountingAccountWithoutTypeCodeStaysWithoutTypeCode()
        {
            InvoiceDescriptor desc = InvoiceDescriptor.Load(_makeSurePathIsCrossPlatformCompatible(ExtendedSample));
            Assert.IsNull(desc.GetReceivableSpecifiedTradeAccountingAccounts().Single().TradeAccountTypeCode);

            XDocument doc = _Save(desc, Profile.Extended, ZUGFeRDFormats.CII);

            XElement account = doc.Descendants(Ram + "ReceivableSpecifiedTradeAccountingAccount").Single();
            Assert.IsNull(account.Element(Ram + "TypeCode"), "ram:TypeCode must not be written when absent");
        } // !AccountingAccountWithoutTypeCodeStaysWithoutTypeCode()


        [TestMethod]
        [DataRow(ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDFormats.UBL)]
        public void AdditionalDocumentWithoutTypeCodeStaysWithoutTypeCode(ZUGFeRDFormats format)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.AddAdditionalReferencedDocument("ANLAGE-1", typeCode: null, name: "Leistungsnachweis");

            InvoiceDescriptor loaded = _Roundtrip(desc, Profile.XRechnung, format);
            AdditionalReferencedDocument document = loaded.AdditionalReferencedDocuments.Single(d => d.ID == "ANLAGE-1");
            Assert.IsNull(document.TypeCode);

            XDocument doc = _Save(loaded, Profile.XRechnung, format);
            if (format == ZUGFeRDFormats.UBL)
            {
                XElement reference = doc.Descendants(Cac + "AdditionalDocumentReference").Single(e => e.Element(Cbc + "ID")?.Value == "ANLAGE-1");
                Assert.IsNull(reference.Element(Cbc + "DocumentTypeCode"));
            }
            else
            {
                XElement reference = doc.Descendants(Ram + "AdditionalReferencedDocument").Single(e => e.Element(Ram + "IssuerAssignedID")?.Value == "ANLAGE-1");
                Assert.IsNull(reference.Element(Ram + "TypeCode"));
            }
        } // !AdditionalDocumentWithoutTypeCodeStaysWithoutTypeCode()


        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20, ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDVersion.Version23, ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDVersion.Version23, ZUGFeRDFormats.UBL)]
        public void AllowanceAndChargeWithoutReasonCodeStayWithoutReasonCode(ZUGFeRDVersion version, ZUGFeRDFormats format)
        {
            Profile profile = format == ZUGFeRDFormats.UBL ? Profile.XRechnung : Profile.Comfort;
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.AddTradeAllowance(null, CurrencyCodes.EUR, 10m, null, "Treuerabatt", TaxTypes.VAT, TaxCategoryCodes.S, 19m);
            desc.AddTradeCharge(null, CurrencyCodes.EUR, 5m, null, "Verpackung", TaxTypes.VAT, TaxCategoryCodes.S, 19m);

            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile, format);
            stream.Seek(0, SeekOrigin.Begin);
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(stream);

            Assert.IsNull(loaded.GetTradeAllowances().Single(a => a.Reason == "Treuerabatt").ReasonCode);
            Assert.IsNull(loaded.GetTradeCharges().Single(c => c.Reason == "Verpackung").ReasonCode);
        } // !AllowanceAndChargeWithoutReasonCodeStayWithoutReasonCode()


        private static InvoiceDescriptor _Roundtrip(InvoiceDescriptor desc, Profile profile, ZUGFeRDFormats format)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, profile, format);
            stream.Seek(0, SeekOrigin.Begin);
            return InvoiceDescriptor.Load(stream);
        } // !_Roundtrip()


        private static XDocument _Save(InvoiceDescriptor desc, Profile profile, ZUGFeRDFormats format)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, profile, format);
            stream.Seek(0, SeekOrigin.Begin);
            return XDocument.Load(stream);
        } // !_Save()
    }
}
