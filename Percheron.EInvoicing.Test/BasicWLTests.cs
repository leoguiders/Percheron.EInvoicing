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
using System.Xml.Linq;
using System.Xml.Schema;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// BASIC WL with ZUGFeRD 2.3+: can be saved to a file, has no invoice lines and is valid against the
    /// Factur-X 1.08 BASIC WL schema. See docs/validation/baseline.md, finding 4.
    /// </summary>
    [TestClass]
    public class BasicWLTests : TestBase
    {
        private static readonly XNamespace Ram = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100";

        private const string BasicWLSample = @"..\..\..\..\documentation\zugferd240de\Beispiele\1. BASIC WL\BASIC-WL_Einfach\BASIC-WL_Einfach.xml";
        private const string BasicWLSchema = @"..\..\..\..\documentation\zugferd240de\Schema\1_Factur-X_1.08_BASICWL\FACTUR-X_BASIC-WL.xsd";


        [TestMethod]
        public void OfficialSampleCanBeSavedToFileAndIsSchemaValid()
        {
            InvoiceDescriptor desc = InvoiceDescriptor.Load(_makeSurePathIsCrossPlatformCompatible(BasicWLSample));
            Assert.AreEqual(Profile.BasicWL, desc.Profile);

            string path = Path.Combine(Path.GetTempPath(), $"basicwl-{Guid.NewGuid():N}.xml");
            try
            {
                desc.Save(path, ZUGFeRDVersion.Version23, Profile.BasicWL); // threw UnsupportedException before

                List<string> errors = _ValidateAgainstSchema(path, _makeSurePathIsCrossPlatformCompatible(BasicWLSchema));
                Assert.IsEmpty(errors, String.Join(Environment.NewLine, errors));
                Assert.AreEqual(Profile.BasicWL, InvoiceDescriptor.Load(path).Profile);
            }
            finally
            {
                File.Delete(path);
            }
        } // !OfficialSampleCanBeSavedToFileAndIsSchemaValid()


        [TestMethod]
        public void InvoiceLinesAreNotWritten()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            Assert.IsNotEmpty(desc.GetTradeLineItems());

            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.BasicWL);
            stream.Seek(0, SeekOrigin.Begin);
            XDocument doc = XDocument.Load(stream);

            Assert.IsFalse(doc.Descendants(Ram + "IncludedSupplyChainTradeLineItem").Any(), "BASIC WL has no invoice lines (BG-25)");
            Assert.IsNotNull(doc.Descendants(Ram + "SpecifiedTradeSettlementHeaderMonetarySummation").SingleOrDefault());
        } // !InvoiceLinesAreNotWritten()


        private static List<string> _ValidateAgainstSchema(string path, string schemaPath)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(path);
            XmlSchemaSet schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
            schemas.Add(null, schemaPath);
            doc.Schemas.Add(schemas);

            List<string> errors = new List<string>();
            doc.Validate((sender, args) => errors.Add(args.Message));
            return errors;
        } // !_ValidateAgainstSchema()
    }
}
