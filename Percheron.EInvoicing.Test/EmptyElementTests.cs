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
    /// No empty elements (PEPPOL-EN16931-R008); ram:ApplicableHeaderTradeDelivery is the only exception, as in the rule.
    /// See docs/validation/baseline.md, findings 5 and 12.
    /// </summary>
    [TestClass]
    public class EmptyElementTests : TestBase
    {
        private const string PhysiotherapeutSample = @"..\..\..\..\documentation\zugferd233de\Beispiele\3. EN16931\EN16931_Physiotherapeut\EN16931_Physiotherapeut.xml";


        [TestMethod]
        public void XRechnungPaymentTermsWithoutTextHaveNoEmptyDescription()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.ClearTradePaymentTerms();
            desc.AddTradePaymentTerms(description: null, dueDate: new DateTime(2018, 4, 4));

            XDocument doc = _Save(desc, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.CII);

            _AssertNoEmptyElements(doc);
        } // !XRechnungPaymentTermsWithoutTextHaveNoEmptyDescription()


        [TestMethod]
        public void EmptyProcuringProjectOfOfficialSampleIsNotWritten()
        {
            // the official 2.3.3 sample contains <ram:SpecifiedProcuringProject> with empty ID and Name
            InvoiceDescriptor desc = InvoiceDescriptor.Load(_makeSurePathIsCrossPlatformCompatible(PhysiotherapeutSample));

            XDocument doc = _Save(desc, ZUGFeRDVersion.Version23, Profile.Comfort, ZUGFeRDFormats.CII);

            _AssertNoEmptyElements(doc);
        } // !EmptyProcuringProjectOfOfficialSampleIsNotWritten()


        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20)]
        [DataRow(ZUGFeRDVersion.Version23)]
        public void AccountWithoutIbanHasNoEmptyIbanId(ZUGFeRDVersion version)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.CreditorBankAccounts.Clear();
            desc.AddCreditorFinancialAccount(iban: null, bic: null, id: "DE79000000001234567890", name: "Konto");

            XDocument doc = _Save(desc, version, Profile.Comfort, ZUGFeRDFormats.CII);

            _AssertNoEmptyElements(doc);
        } // !AccountWithoutIbanHasNoEmptyIbanId()


        [TestMethod]
        public void ContractReferenceWithoutIdIsNotWritten()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.ContractReferencedDocument = new ContractReferencedDocument { ID = "" };

            XDocument doc = _Save(desc, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.CII);

            _AssertNoEmptyElements(doc);
        } // !ContractReferenceWithoutIdIsNotWritten()


        [TestMethod]
        public void UblTaxRegistrationWithoutNumberIsNotWritten()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.AddSellerTaxRegistration("", TaxRegistrationSchemeID.FC);

            XDocument doc = _Save(desc, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);

            _AssertNoEmptyElements(doc);
        } // !UblTaxRegistrationWithoutNumberIsNotWritten()


        private static XDocument _Save(InvoiceDescriptor desc, ZUGFeRDVersion version, Profile profile, ZUGFeRDFormats format)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile, format);
            stream.Seek(0, SeekOrigin.Begin);
            return XDocument.Load(stream);
        } // !_Save()


        private static void _AssertNoEmptyElements(XDocument doc)
        {
            // same condition as PEPPOL-EN16931-R008: no child elements and no text
            List<string> empty = doc.Descendants()
                .Where(e => !e.HasElements && String.IsNullOrWhiteSpace(e.Value))
                .Where(e => e.Name.LocalName != "ApplicableHeaderTradeDelivery")
                .Select(e => e.Name.LocalName)
                .ToList();
            Assert.IsEmpty(empty, "empty elements: " + String.Join(", ", empty));
        } // !_AssertNoEmptyElements()
    }
}
