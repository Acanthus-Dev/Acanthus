# Changelog

All packages share one version and follow [SemVer](docs/VERSIONING.md). While the version is `0.x`, the public API may change in minor releases; the wire format (version 1) will not.

## 0.1.0-preview.2 (2026-12-23)

### Added
- First release of `@acanthus/client` and `@acanthus/typegen` on npm.
- Benchmarks against MessagePack and Protobuf, with compression timed separately and the schema fetch counted (`docs/BENCHMARKS.md`).
- `GET /products/large` in the sample API and a console client, `samples/Acanthus.SampleClient`, that prints JSON and CCF sizes.
- Package icon; plain-language package descriptions and READMEs.
- `CONTRIBUTING.md`, this changelog, issue templates and `docs/FRAMEWORK-SUPPORT.md`.

### Fixed
- The sample API started in the Production environment with the documented command, so the "CCF decode" toggle was missing from Scalar.
- The documented install commands failed: preview packages need `--prerelease`, and the npm packages did not exist yet.
- Links in the `Acanthus.Core` package README that did not work on nuget.org.

There are no changes to the libraries' code, public API or wire format.

## 0.1.0-preview.1 (2026-12-22)

First public preview on nuget.org: `Acanthus.Core`, `Acanthus.AspNetCore`, `Acanthus.Client` and `Acanthus.Scalar`, targeting .NET 10.

- CCF wire format version 1 with optional dictionary mode (feature `d`).
- ASP.NET Core output formatter, `CcfResults.Ok` for minimal APIs, schema endpoint, `Ccf` metrics, automatic JSON fallback.
- `HttpClient` client with a verified schema cache and JSON retry.
- OpenAPI descriptions and a decode toggle for the Scalar UI.
- TypeScript client and type generator in the repository (not published to npm).
