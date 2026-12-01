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
using System.Text;
using System.Xml.Linq;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Specification identifier (BT-24): XRechnung 3.0 extension is kept, CVD is recognised.
    /// See docs/validation/baseline.md, finding 8.
    /// </summary>
    [TestClass]
    public class SpecificationIdentifierTests : TestBase
    {
        private const string Standard = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0";
        private const string Extension = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0#conformant#urn:xeinkauf.de:kosit:extension:xrechnung_3.0";
        private const string Cvd = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0#compliant#urn:xeinkauf.de:kosit:xrechnung:cvd_0.9";

        private static readonly XNamespace Ram = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";


        [TestMethod]
        [DataRow(ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDFormats.UBL)]
        public void ExtensionIdentifierSurvivesRoundtrip(ZUGFeRDFormats format)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SpecificationIdentifier = Extension;

            string xml = _Save(desc, Profile.XRechnung, format);
            Assert.AreEqual(Extension, _WrittenIdentifier(xml, format));

            InvoiceDescriptor loaded = _Load(xml);
            Assert.AreEqual(Profile.XRechnung, loaded.Profile);
            Assert.AreEqual(Extension, loaded.SpecificationIdentifier);
            Assert.AreEqual(Extension, _WrittenIdentifier(_Save(loaded, Profile.XRechnung, format), format));
        } // !ExtensionIdentifierSurvivesRoundtrip()


        [TestMethod]
        public void CiiCvdInvoiceCanBeLoadedAndIsWrittenAsStandardXRechnung()
        {
            string standardXml = _Save(new InvoiceProvider().CreateInvoice(), Profile.XRechnung, ZUGFeRDFormats.CII);
            string cvdXml = standardXml.Replace($">{Standard}<", $">{Cvd}<");
            Assert.AreNotEqual(standardXml, cvdXml);

            InvoiceDescriptor loaded = _Load(cvdXml); // threw UnsupportedException before
            Assert.AreEqual(Profile.XRechnung, loaded.Profile);
            Assert.AreEqual(Cvd, loaded.SpecificationIdentifier);

            // CVD data is not modelled, so the invoice is written as standard XRechnung
            Assert.AreEqual(Standard, _WrittenIdentifier(_Save(loaded, Profile.XRechnung, ZUGFeRDFormats.CII), ZUGFeRDFormats.CII));
        } // !CiiCvdInvoiceCanBeLoadedAndIsWrittenAsStandardXRechnung()


        [TestMethod]
        [DataRow(Profile.XRechnung, "urn:cen.eu:en16931:2017#compliant#urn:zugferd.de:2p0:basic", Standard)]
        [DataRow(Profile.XRechnung, "something else", Standard)]
        [DataRow(Profile.Comfort, Extension, "urn:cen.eu:en16931:2017")]
        public void OtherIdentifiersAreReplacedByTheProfileDefault(Profile profile, string specificationIdentifier, string expected)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SpecificationIdentifier = specificationIdentifier;

            Assert.AreEqual(expected, _WrittenIdentifier(_Save(desc, profile, ZUGFeRDFormats.CII), ZUGFeRDFormats.CII));
        } // !OtherIdentifiersAreReplacedByTheProfileDefault()


        private static string _Save(InvoiceDescriptor desc, Profile profile, ZUGFeRDFormats format)
        {
            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, profile, format);
            return Encoding.UTF8.GetString(stream.ToArray());
        } // !_Save()


        private static InvoiceDescriptor _Load(string xml)
        {
            using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
            return InvoiceDescriptor.Load(stream);
        } // !_Load()


        private static string? _WrittenIdentifier(string xml, ZUGFeRDFormats format)
        {
            XDocument doc = XDocument.Parse(xml);
            return format == ZUGFeRDFormats.UBL
                ? doc.Root!.Element(Cbc + "CustomizationID")?.Value
                : doc.Descendants(Ram + "GuidelineSpecifiedDocumentContextParameter").Single().Element(Ram + "ID")?.Value;
        } // !_WrittenIdentifier()
    }
}
