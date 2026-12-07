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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Schema;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// ZUGFeRD 2.5.2 / Factur-X 1.09.2 EXTENDED model additions: financial adjustments, manufacturer party,
    /// payer BIC and account name. Also: the payer account had AccountName (COMFORT+) and ProprietaryID (all
    /// profiles) written, which the schemas do not allow.
    /// </summary>
    [TestClass]
    public class Extended252ModelTests : TestBase
    {
        private const string SchemaDir = @"..\..\..\..\documentation\zugferd252de\Schema\";


        private static MemoryStream _save(InvoiceDescriptor desc, Profile profile)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, profile, ZUGFeRDFormats.CII);
            ms.Position = 0;
            return ms;
        } // !_save()


        private static InvoiceDescriptor _create()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.AddFinancialAdjustment("Kursdifferenz", 12.34m);
            desc.TradeLineItems[0].Manufacturer = new Party { Name = "Hersteller AG", City = "Stuttgart", Postcode = "70173", Street = "Werkstr. 1", Country = CountryCodes.DE };
            desc.SetPaymentMeans(PaymentMeansTypeCodes.SEPADirectDebit, "Lastschrift");
            desc.AddDebitorFinancialAccount("DE21860000000086001055", "MARKDEF1860", id: "KTO-1");
            desc.GetDebitorFinancialAccounts().Single().Name = "Kaeufer GmbH";
            return desc;
        } // !_create()


        private List<string> _schemaErrors(Stream stream, string schema)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(stream);
            XmlSchemaSet schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
            schemas.Add(null, _makeSurePathIsCrossPlatformCompatible(SchemaDir + schema));
            doc.Schemas.Add(schemas);
            List<string> errors = new List<string>();
            doc.Validate((sender, args) => errors.Add(args.Message));
            return errors;
        } // !_schemaErrors()


        [TestMethod]
        public void ExtendedAdditionsSurviveTheRoundtrip()
        {
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(_create(), Profile.Extended));

            FinancialAdjustment adjustment = loaded.FinancialAdjustments.Single();
            Assert.AreEqual("Kursdifferenz", adjustment.Reason);
            Assert.AreEqual(12.34m, adjustment.ActualAmount);
            Assert.AreEqual("Hersteller AG", loaded.TradeLineItems[0].Manufacturer?.Name);
            Assert.AreEqual(CountryCodes.DE, loaded.TradeLineItems[0].Manufacturer.Country);

            BankAccount debitor = loaded.GetDebitorFinancialAccounts().Single();
            Assert.AreEqual("DE21860000000086001055", debitor.IBAN);
            Assert.AreEqual("MARKDEF1860", debitor.BIC);
            Assert.AreEqual("Kaeufer GmbH", debitor.Name);
        } // !ExtendedAdditionsSurviveTheRoundtrip()


        [TestMethod]
        [DataRow(Profile.Extended, @"4_Factur-X_1.09.2_EXTENDED\Factur-X_1.09.2_EXTENDED.xsd")]
        [DataRow(Profile.Comfort, @"3_Factur-X_1.09.2_EN16931\Factur-X_1.09.2_EN16931.xsd")]
        [DataRow(Profile.Basic, @"2_Factur-X_1.09.2_BASIC\Factur-X_1.09.2_BASIC.xsd")]
        public void InvoiceWithAdditionsIsSchemaValid(Profile profile, string schema)
        {
            List<string> errors = _schemaErrors(_save(_create(), profile), schema);
            Assert.IsEmpty(errors, String.Join(Environment.NewLine, errors));
        } // !InvoiceWithAdditionsIsSchemaValid()


        [TestMethod]
        public void FinancialAdjustmentAmountHasNoCurrency()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_create(), Profile.Extended));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");
            XmlNode amount = doc.SelectSingleNode("//ram:SpecifiedFinancialAdjustment/ram:ActualAmount", ns);
            Assert.AreEqual("12.34", amount?.InnerText);
            Assert.IsNull(amount.Attributes["currencyID"]);
            Assert.IsNotNull(doc.SelectSingleNode("//ram:SpecifiedFinancialAdjustment/preceding-sibling::ram:SpecifiedTradeSettlementHeaderMonetarySummation", ns));
        } // !FinancialAdjustmentAmountHasNoCurrency()
    }
}
