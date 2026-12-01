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

namespace Percheron.EInvoicing.Test
{
    /// <summary>
    /// Finding 13: every save path runs the built-in validation unless InvoiceFormatOptions.SkipValidation is set.
    /// </summary>
    [TestClass]
    public class SaveValidationTests : TestBase
    {
        private static InvoiceDescriptor _createXRechnungWithoutSellerContact()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.SellerContact = null; // violates BR-DE-2
            return desc;
        } // !_createXRechnungWithoutSellerContact()


        [TestMethod]
        [DataRow(ZUGFeRDFormats.CII)]
        [DataRow(ZUGFeRDFormats.UBL)]
        public void SaveToStreamValidates(ZUGFeRDFormats format)
        {
            InvoiceDescriptor desc = _createXRechnungWithoutSellerContact();

            using MemoryStream stream = new MemoryStream();
            Assert.ThrowsExactly<MissingDataException>(() => desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, format));
            Assert.AreEqual(0, stream.Length);
        } // !SaveToStreamValidates()


        [TestMethod]
        public void SaveToFileValidatesAndDoesNotCreateFile()
        {
            InvoiceDescriptor desc = _createXRechnungWithoutSellerContact();
            string path = Path.Combine(Path.GetTempPath(), "percheron-save-validation-" + System.Guid.NewGuid().ToString("N") + ".xml");

            Assert.ThrowsExactly<MissingDataException>(() => desc.Save(path, ZUGFeRDVersion.Version23, Profile.XRechnung));
            Assert.IsFalse(File.Exists(path));
        } // !SaveToFileValidatesAndDoesNotCreateFile()


        [TestMethod]
        public void SkipValidationSavesAnyway()
        {
            InvoiceDescriptor desc = _createXRechnungWithoutSellerContact();
            InvoiceFormatOptions options = InvoiceOptionsBuilder.Create().SkipValidation().Build();

            using MemoryStream stream = new MemoryStream();
            desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung, ZUGFeRDFormats.CII, options);
            Assert.IsGreaterThan(0L, stream.Length);
        } // !SkipValidationSavesAnyway()


        [TestMethod]
        public void SkipValidationIsOffByDefaultAndCopiedByFrom()
        {
            Assert.IsFalse(InvoiceOptionsBuilder.CreateDefault().Build().SkipValidation);
            Assert.IsFalse(new InvoiceFormatOptions().SkipValidation);

            InvoiceFormatOptions skip = InvoiceOptionsBuilder.Create().SkipValidation().Build();
            Assert.IsTrue(InvoiceOptionsBuilder.From(skip).Build().SkipValidation);
        } // !SkipValidationIsOffByDefaultAndCopiedByFrom()


        [TestMethod]
        public void Zugferd20BasicWLIsRejectedOnStreamSave()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();

            using MemoryStream stream = new MemoryStream();
            Assert.ThrowsExactly<UnsupportedException>(() => desc.Save(stream, ZUGFeRDVersion.Version20, Profile.BasicWL));
        } // !Zugferd20BasicWLIsRejectedOnStreamSave()


        [TestMethod]
        public void XRechnungInvoiceTypeIsCheckedOnStreamSave()
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            desc.Type = InvoiceType.DebitNote; // not allowed by BR-DE-17

            using MemoryStream stream = new MemoryStream();
            Assert.ThrowsExactly<UnsupportedException>(() => desc.Save(stream, ZUGFeRDVersion.Version23, Profile.XRechnung));
        } // !XRechnungInvoiceTypeIsCheckedOnStreamSave()
    }
}
