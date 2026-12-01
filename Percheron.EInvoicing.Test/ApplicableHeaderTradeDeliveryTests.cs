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
using System.Xml;
using System.Xml.Schema;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// ram:ApplicableHeaderTradeDelivery (BG-13) is mandatory in every CII profile, even without delivery data.
    /// See docs/validation/baseline.md, finding 1.
    /// </summary>
    [TestClass]
    public class ApplicableHeaderTradeDeliveryTests : TestBase
    {
        private const string MinimumSample = @"..\..\..\..\documentation\zugferd240de\Beispiele\0. MINIMUM\MINIMUM_Buchungshilfe\MINIMUM_Buchungshilfe.xml";
        private const string MinimumSchema = @"..\..\..\..\documentation\zugferd240de\Schema\0_Factur-X_1.08_MINIMUM\FACTUR-X_MINIMUM.xsd";

        [TestMethod]
        public void RoundtripOfOfficialMinimumSampleIsSchemaValid()
        {
            InvoiceDescriptor desc = InvoiceDescriptor.Load(_makeSurePathIsCrossPlatformCompatible(MinimumSample));

            XmlDocument doc = _Save(desc, ZUGFeRDVersion.Version23, Profile.Minimum);

            Assert.IsNotNull(_SelectDelivery(doc));
            List<string> errors = _ValidateAgainstSchema(doc, _makeSurePathIsCrossPlatformCompatible(MinimumSchema));
            Assert.IsEmpty(errors, String.Join(Environment.NewLine, errors));
        } // !RoundtripOfOfficialMinimumSampleIsSchemaValid()


        [TestMethod]
        [DataRow(ZUGFeRDVersion.Version20, Profile.Basic)]
        [DataRow(ZUGFeRDVersion.Version20, Profile.Comfort)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.Minimum)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.Basic)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.Comfort)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.Extended)]
        [DataRow(ZUGFeRDVersion.Version23, Profile.XRechnung)]
        public void DeliveryIsWrittenWithoutDeliveryData(ZUGFeRDVersion version, Profile profile)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.ActualDeliveryDate = null; // the only delivery data of the test invoice

            XmlDocument doc = _Save(desc, version, profile);

            XmlNode? delivery = _SelectDelivery(doc);
            Assert.IsNotNull(delivery, "ram:ApplicableHeaderTradeDelivery is missing");
            Assert.IsFalse(delivery.HasChildNodes, "expected an empty ram:ApplicableHeaderTradeDelivery");
        } // !DeliveryIsWrittenWithoutDeliveryData()


        private static XmlDocument _Save(InvoiceDescriptor desc, ZUGFeRDVersion version, Profile profile)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile);
            stream.Seek(0, SeekOrigin.Begin);

            XmlDocument doc = new XmlDocument();
            doc.Load(stream);
            return doc;
        } // !_Save()


        private static XmlNode? _SelectDelivery(XmlDocument doc)
        {
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("rsm", "urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100");
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");
            return doc.SelectSingleNode("/rsm:CrossIndustryInvoice/rsm:SupplyChainTradeTransaction/ram:ApplicableHeaderTradeDelivery", ns);
        } // !_SelectDelivery()


        private static List<string> _ValidateAgainstSchema(XmlDocument doc, string schemaPath)
        {
            XmlSchemaSet schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
            schemas.Add(null, schemaPath);
            doc.Schemas.Add(schemas);

            List<string> errors = new List<string>();
            doc.Validate((sender, args) => errors.Add(args.Message));
            return errors;
        } // !_ValidateAgainstSchema()
    }
}
