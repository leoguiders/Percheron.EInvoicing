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
using System.Xml;

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 22 (references): UBL lost preceding invoices beyond the first (BG-3), the tender or lot reference
    /// (BT-17), the external attachment URI (BT-124) and the referenced purchase order line (BT-132).
    /// </summary>
    [TestClass]
    public class UblReferenceRoundtripTests : TestBase
    {
        private static MemoryStream _save(InvoiceDescriptor desc)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.UBL);
            ms.Position = 0;
            return ms;
        } // !_save()


        private static InvoiceDescriptor _createWithReferences(InvoiceType type)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Type = type;
            desc.AddInvoiceReferencedDocument("RE-2025-001", new DateTime(2025, 11, 3));
            desc.AddInvoiceReferencedDocument("RE-2025-002", new DateTime(2025, 11, 17));
            desc.AddAdditionalReferencedDocument("LOS-4711", AdditionalReferencedDocumentTypeCode.PriceSalesCatalogueResponse); // BT-17
            desc.AdditionalReferencedDocuments.Add(new AdditionalReferencedDocument
            {
                ID = "TIMESHEET-1",
                TypeCode = AdditionalReferencedDocumentTypeCode.ReferenceDocument,
                Name = "Timesheet",
                URIID = "https://example.com/timesheet.pdf" // BT-124
            });
            desc.TradeLineItems[0].SetOrderReferencedDocument("PO-1", null, "7"); // BT-132
            desc.SetContractReferencedDocument("CONTRACT-9", null); // BT-12, its position relative to BT-17 differs between Invoice and CreditNote
            return desc;
        } // !_createWithReferences()


        [TestMethod]
        [DataRow(InvoiceType.Invoice)]
        [DataRow(InvoiceType.CreditNote)]
        public void ReferencesSurviveTheRoundtrip(InvoiceType type)
        {
            InvoiceDescriptor loaded = InvoiceDescriptor.Load(_save(_createWithReferences(type)));

            CollectionAssert.AreEqual(new[] { "RE-2025-001", "RE-2025-002" }, loaded.GetInvoiceReferencedDocuments().Select(d => d.ID).ToArray());
            Assert.AreEqual(new DateTime(2025, 11, 17), loaded.GetInvoiceReferencedDocuments()[1].IssueDateTime);
            Assert.AreEqual("LOS-4711", loaded.AdditionalReferencedDocuments.Single(d => d.TypeCode == AdditionalReferencedDocumentTypeCode.PriceSalesCatalogueResponse).ID);
            Assert.AreEqual("https://example.com/timesheet.pdf", loaded.AdditionalReferencedDocuments.Single(d => d.ID == "TIMESHEET-1").URIID);
            Assert.AreEqual("7", loaded.TradeLineItems[0].BuyerOrderReferencedDocument.LineID);
        } // !ReferencesSurviveTheRoundtrip()


        [TestMethod]
        [DataRow(InvoiceType.Invoice, "Invoice-2", "ContractDocumentReference")]
        [DataRow(InvoiceType.CreditNote, "CreditNote-2", "AdditionalDocumentReference")]
        public void TenderReferenceIsWrittenAsOriginatorDocumentReference(InvoiceType type, string rootNamespace, string predecessor)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(_save(_createWithReferences(type)));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ubl", "urn:oasis:names:specification:ubl:schema:xsd:" + rootNamespace);
            ns.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
            ns.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");

            Assert.AreEqual("LOS-4711", doc.SelectSingleNode("/*/cac:OriginatorDocumentReference/cbc:ID", ns)?.InnerText);
            Assert.IsNull(doc.SelectSingleNode("/*/cac:AdditionalDocumentReference[cbc:DocumentTypeCode='50']", ns));
            Assert.AreEqual(2, doc.SelectNodes("/*/cac:BillingReference", ns).Count);
            // supporting documents (BT-122) carry no document type code in UBL (UBL-SR-43)
            Assert.IsNull(doc.SelectSingleNode("/*/cac:AdditionalDocumentReference[cbc:ID='TIMESHEET-1']/cbc:DocumentTypeCode", ns));
            Assert.AreEqual("https://example.com/timesheet.pdf", doc.SelectSingleNode("/*/cac:AdditionalDocumentReference/cac:Attachment/cac:ExternalReference/cbc:URI", ns)?.InnerText);

            // UBL element order: Invoice has OriginatorDocumentReference before ContractDocumentReference,
            // CreditNote after AdditionalDocumentReference
            XmlNode originator = doc.SelectSingleNode("/*/cac:OriginatorDocumentReference", ns);
            if (type == InvoiceType.Invoice)
            {
                Assert.IsNull(originator.SelectSingleNode("preceding-sibling::cac:" + predecessor, ns));
            }
            else
            {
                Assert.IsNotNull(originator.SelectSingleNode("preceding-sibling::cac:" + predecessor, ns));
            }
        } // !TenderReferenceIsWrittenAsOriginatorDocumentReference()
    }
}
