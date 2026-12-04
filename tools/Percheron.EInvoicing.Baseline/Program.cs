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

// Produces library output for the validation baseline:
//   roundtrip <list-file> <out-dir>  load every listed sample (XML or PDF) and write it again
//   generate <out-dir> <source-pdf>  write the unit-test invoice for every version/profile/format
// Writes one JSON line per produced (or failed) file to stdout.

using System.Text.Json;
using Percheron.EInvoicing;
using Percheron.EInvoicing.Pdf;
using Percheron.EInvoicing.Test;

static void Emit(object o) => Console.WriteLine(JsonSerializer.Serialize(o));

static string Slug(string s) =>
    new string(s.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '.' ? c : '_').ToArray());

if (args.Length >= 3 && args[0] == "roundtrip")
{
    Directory.CreateDirectory(args[2]);
    int i = 0;
    foreach (string input in File.ReadAllLines(args[1]).Where(l => l.Trim().Length > 0))
    {
        i++;
        string stage = "load";
        try
        {
            InvoiceDescriptor desc = input.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                ? InvoicePdfProcessor.LoadFromPdf(input)
                : InvoiceDescriptor.Load(input);
            bool isUbl = File.ReadAllText(input).Contains("urn:oasis:names:specification:ubl:schema:xsd:");
            ZUGFeRDFormats format = isUbl ? ZUGFeRDFormats.UBL : ZUGFeRDFormats.CII;
            Profile profile = desc.Profile;
            // Write the same major version as the input (the writers cover 1.0, 2.0 and 2.3+).
            ZUGFeRDVersion version = input.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                ? ZUGFeRDVersion.Version23
                : InvoiceDescriptor.GetVersion(input);
            stage = "save";
            string output = Path.Combine(args[2], $"{i:D4}_{Slug(Path.GetFileNameWithoutExtension(input))}.xml");
            desc.Save(output, version, profile, format);
            Emit(new { kind = "roundtrip", input, output, version = version.ToString(), profile = profile.ToString(), format = format.ToString(), ok = true });
        }
        catch (Exception ex)
        {
            Emit(new { kind = "roundtrip", input, stage, ok = false, error = $"{ex.GetType().Name}: {ex.Message}" });
        }
    }
}
else if (args.Length >= 3 && args[0] == "generate")
{
    Directory.CreateDirectory(args[1]);
    Profile[] profiles = { Profile.Minimum, Profile.BasicWL, Profile.Basic, Profile.Comfort, Profile.Extended, Profile.XRechnung };
    ZUGFeRDVersion[] versions = { ZUGFeRDVersion.Version1, ZUGFeRDVersion.Version20, ZUGFeRDVersion.Version23 };
    foreach (ZUGFeRDVersion version in versions)
    foreach (Profile profile in profiles)
    foreach (ZUGFeRDFormats format in new[] { ZUGFeRDFormats.CII, ZUGFeRDFormats.UBL })
    {
        string name = $"gen_{version}_{profile}_{format}";
        try
        {
            InvoiceDescriptor desc = new InvoiceProvider().CreateInvoice();
            string output = Path.Combine(args[1], name + ".xml");
            desc.Save(output, version, profile, format);
            Emit(new { kind = "generate", output, version = version.ToString(), profile = profile.ToString(), format = format.ToString(), ok = true });

            if (format == ZUGFeRDFormats.CII && version == ZUGFeRDVersion.Version23)
            {
                string pdf = Path.Combine(args[1], name + ".pdf");
                InvoicePdfProcessor.SaveToPdf(pdf, version, profile, format, args[2], new InvoiceProvider().CreateInvoice());
                Emit(new { kind = "generate-pdf", output = pdf, version = version.ToString(), profile = profile.ToString(), format = format.ToString(), ok = true });
            }
        }
        catch (Exception ex)
        {
            Emit(new { kind = "generate", name, version = version.ToString(), profile = profile.ToString(), format = format.ToString(), ok = false, error = $"{ex.GetType().Name}: {ex.Message}" });
        }
    }
}
else
{
    Console.Error.WriteLine("usage: roundtrip <list-file> <out-dir> | generate <out-dir> <source-pdf>");
    return 2;
}
return 0;
