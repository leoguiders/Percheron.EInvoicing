# Percheron.EInvoicing

Read and write ZUGFeRD, Factur-X and XRechnung e-invoices in .NET, including .NET Framework 4.6.2+.
Open-source (Apache-2.0) continuation of [ZUGFeRD-csharp](https://github.com/stephanstapel/ZUGFeRD-csharp).

> **Status:** work in progress. No packages have been published to NuGet yet.

## Origin

ZUGFeRD-csharp was created by Stephan Stapel in 2013 and maintained by him and many contributors until November 30, 2026. Its development continues commercially as FactoorSharp. Percheron.EInvoicing continues the open-source code base under the Apache License 2.0 and keeps the full version history of the original project. See [NOTICE.txt](NOTICE.txt) for attribution.

Percheron.EInvoicing is maintained independently and is not affiliated with Stephan Stapel, STwo Industries GmbH, FeRD or FNFE-MPE.

## Goals

- Keep supporting .NET Framework 4.6.2+ alongside .NET Standard 2.0 and modern .NET.
- Follow new versions of ZUGFeRD/Factur-X and XRechnung, validated against the official validators and sample files.
- Keep the public API stable so that existing ZUGFeRD-csharp users can migrate with minimal changes.

## Documentation

- [Getting started](docs/getting-started.md)
- [Profiles and formats](docs/profiles-and-formats.md)
- [ZUGFeRD details](docs/zugferd-details.md)
- [References](docs/references.md)

The documentation is inherited from ZUGFeRD-csharp and is being updated.

## Deutsch

Percheron.EInvoicing ist eine Open-Source-Bibliothek für .NET zum Erstellen und Lesen von E-Rechnungen in den Formaten ZUGFeRD, Factur-X und XRechnung. Sie führt die Codebasis von ZUGFeRD-csharp unter der Apache-Lizenz 2.0 weiter und unterstützt weiterhin das .NET Framework ab Version 4.6.2.

## License

Apache License 2.0, see [LICENSE.txt](LICENSE.txt) and [NOTICE.txt](NOTICE.txt).
