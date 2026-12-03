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
    /// The unit-test invoice written with ZUGFeRD 2.3+ must be valid against the official Factur-X 1.08 schema of
    /// the profile. Runs on every target framework incl. net48. See docs/validation/baseline.md, findings 15-17.
    /// </summary>
    [TestClass]
    public class GeneratedInvoiceSchemaTests : TestBase
    {
        private const string SchemaDir = @"..\..\..\..\documentation\zugferd240de\Schema\";
        private const string Schema252Dir = @"..\..\..\..\documentation\zugferd252de\Schema\";
        private const string Schema20Dir = @"..\..\..\..\documentation\zugferd20\Schema\";


        [TestMethod]
        [DataRow(Profile.Minimum, @"0_Factur-X_1.08_MINIMUM\FACTUR-X_MINIMUM.xsd")]
        [DataRow(Profile.BasicWL, @"1_Factur-X_1.08_BASICWL\FACTUR-X_BASIC-WL.xsd")]
        [DataRow(Profile.Basic, @"2_Factur-X_1.08_BASIC\FACTUR-X_BASIC.xsd")]
        [DataRow(Profile.Comfort, @"3_Factur-X_1.08_EN16931\FACTUR-X_EN16931.xsd")]
        [DataRow(Profile.Extended, @"4_Factur-X_1.08_EXTENDED\FACTUR-X_EXTENDED.xsd")]
        public void GeneratedInvoiceIsSchemaValid(Profile profile, string schema)
        {
            _AssertSchemaValid(ZUGFeRDVersion.Version23, profile, SchemaDir + schema);
        } // !GeneratedInvoiceIsSchemaValid()


        /// <summary>ZUGFeRD 2.5.2 / Factur-X 1.09.2 schemas (only the schemas of the info package are in the repository).</summary>
        [TestMethod]
        [DataRow(Profile.Minimum, @"0_Factur-X_1.09.2_MINIMUM\Factur-X_1.09.2_MINIMUM.xsd")]
        [DataRow(Profile.BasicWL, @"1_Factur-X_1.09.2_BASICWL\Factur-X_1.09.2_BASICWL.xsd")]
        [DataRow(Profile.Basic, @"2_Factur-X_1.09.2_BASIC\Factur-X_1.09.2_BASIC.xsd")]
        [DataRow(Profile.Comfort, @"3_Factur-X_1.09.2_EN16931\Factur-X_1.09.2_EN16931.xsd")]
        [DataRow(Profile.Extended, @"4_Factur-X_1.09.2_EXTENDED\Factur-X_1.09.2_EXTENDED.xsd")]
        public void GeneratedInvoiceIsSchemaValidFacturX1092(Profile profile, string schema)
        {
            _AssertSchemaValid(ZUGFeRDVersion.Version23, profile, Schema252Dir + schema);
        } // !GeneratedInvoiceIsSchemaValidFacturX1092()


        /// <summary>
        /// ZUGFeRD 2.0 against the official ZUGFeRD 2.0 schemas.
        /// MINIMUM is not checked here: the ZUGFeRD 2.0 schema is shared with BASIC WL and requires elements
        /// (VAT breakdown, line total) that the current MINIMUM rules forbid. The writer follows the current rules,
        /// see <see cref="GeneratedZugferd20InvoiceIsFacturXSchemaValid"/>.
        /// </summary>
        [TestMethod]
        [DataRow(Profile.Basic, @"EN16931\zugferd2p0_en16931.xsd")]
        [DataRow(Profile.Comfort, @"EN16931\zugferd2p0_en16931.xsd")]
        [DataRow(Profile.Extended, @"EXTENDED\zugferd2p0_extended.xsd")]
        public void GeneratedZugferd20InvoiceIsSchemaValid(Profile profile, string schema)
        {
            _AssertSchemaValid(ZUGFeRDVersion.Version20, profile, Schema20Dir + schema);
        } // !GeneratedZugferd20InvoiceIsSchemaValid()


        /// <summary>ZUGFeRD 2.0 against the current Factur-X schemas, as Mustang validates it.</summary>
        [TestMethod]
        [DataRow(Profile.Minimum, @"0_Factur-X_1.08_MINIMUM\FACTUR-X_MINIMUM.xsd")]
        [DataRow(Profile.Basic, @"2_Factur-X_1.08_BASIC\FACTUR-X_BASIC.xsd")]
        [DataRow(Profile.Comfort, @"3_Factur-X_1.08_EN16931\FACTUR-X_EN16931.xsd")]
        [DataRow(Profile.Extended, @"4_Factur-X_1.08_EXTENDED\FACTUR-X_EXTENDED.xsd")]
        public void GeneratedZugferd20InvoiceIsFacturXSchemaValid(Profile profile, string schema)
        {
            _AssertSchemaValid(ZUGFeRDVersion.Version20, profile, SchemaDir + schema);
        } // !GeneratedZugferd20InvoiceIsFacturXSchemaValid()


        private void _AssertSchemaValid(ZUGFeRDVersion version, Profile profile, string schemaPath)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();

            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, version, profile);
            stream.Seek(0, SeekOrigin.Begin);

            XmlDocument doc = new XmlDocument();
            doc.Load(stream);
            XmlSchemaSet schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
            schemas.Add(null, _makeSurePathIsCrossPlatformCompatible(schemaPath));
            doc.Schemas.Add(schemas);

            List<string> errors = new List<string>();
            doc.Validate((sender, args) => errors.Add(args.Message));
            Assert.IsEmpty(errors, String.Join(Environment.NewLine, errors));
        } // !_AssertSchemaValid()
    }
}
