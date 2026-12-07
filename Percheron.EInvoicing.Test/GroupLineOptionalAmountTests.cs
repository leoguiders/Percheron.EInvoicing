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
    /// ZUGFeRD 2.5.2 EXTENDED: GROUP and INFORMATION lines (BT-X-8) may come without line net amount and tax.
    /// The writer must not calculate an amount for them; DETAIL lines and other profiles keep the calculation.
    /// </summary>
    [TestClass]
    public class GroupLineOptionalAmountTests : TestBase
    {
        private static XmlDocument _save(InvoiceDescriptor desc, Profile profile)
        {
            MemoryStream ms = new MemoryStream();
            desc.Save(ms, ZUGFeRDVersion.Version23, profile, ZUGFeRDFormats.CII);
            ms.Position = 0;
            XmlDocument doc = new XmlDocument();
            doc.Load(ms);
            return doc;
        } // !_save()


        private static InvoiceDescriptor _withGroupLine(LineStatusReasonCodes reason)
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            TradeLineItem group = desc.TradeLineItems[0];
            group.SetLineStatus(LineStatusCodes.New, reason);
            group.LineTotalAmount = null; // no amount on the group level
            return desc;
        } // !_withGroupLine()


        private static XmlNode _firstLineSummation(XmlDocument doc)
        {
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ram", "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100");
            return doc.SelectSingleNode("//ram:IncludedSupplyChainTradeLineItem[1]/ram:SpecifiedLineTradeSettlement/ram:SpecifiedTradeSettlementLineMonetarySummation", ns);
        } // !_firstLineSummation()


        [TestMethod]
        [DataRow(LineStatusReasonCodes.GROUP)]
        [DataRow(LineStatusReasonCodes.INFORMATION)]
        public void NoAmountIsInventedForGroupAndInformationLines(LineStatusReasonCodes reason)
        {
            XmlDocument doc = _save(_withGroupLine(reason), Profile.Extended);
            Assert.IsNull(_firstLineSummation(doc));

            MemoryStream ms = new MemoryStream();
            _withGroupLine(reason).Save(ms, ZUGFeRDVersion.Version23, Profile.Extended, ZUGFeRDFormats.CII);
            ms.Position = 0;
            Assert.IsNull(InvoiceDescriptor.Load(ms).TradeLineItems[0].LineTotalAmount);
        } // !NoAmountIsInventedForGroupAndInformationLines()


        [TestMethod]
        public void GivenGroupAmountIsWritten()
        {
            InvoiceDescriptor desc = _withGroupLine(LineStatusReasonCodes.GROUP);
            desc.TradeLineItems[0].LineTotalAmount = 123.45m;
            Assert.AreEqual("123.45", _firstLineSummation(_save(desc, Profile.Extended))?.FirstChild?.InnerText);
        } // !GivenGroupAmountIsWritten()


        [TestMethod]
        public void DetailLinesAndOtherProfilesKeepTheCalculatedAmount()
        {
            InvoiceDescriptor detail = new InvoiceProvider().CreateInvoice();
            detail.TradeLineItems[0].LineTotalAmount = null;
            Assert.IsNotNull(_firstLineSummation(_save(detail, Profile.Extended)));

            // outside EXTENDED BT-X-8 does not exist and BT-131 stays mandatory
            Assert.IsNotNull(_firstLineSummation(_save(_withGroupLine(LineStatusReasonCodes.GROUP), Profile.Comfort)));
        } // !DetailLinesAndOtherProfilesKeepTheCalculatedAmount()
    }
}
