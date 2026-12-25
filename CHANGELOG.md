# Changelog

All packages share one version and follow [SemVer](docs/VERSIONING.md). While the version is `0.x`, the public API may change in minor releases; the wire format (version 1) will not.

## Unreleased

### Fixed
- Encode errors about strings (unpaired surrogate, string limit) name the field at fault, so the server log shows which one made a response fall back to JSON. Thanks to [@Anilduz](https://github.com/Anilduz) ([#11](https://github.com/Acanthus-Dev/Ccf/pull/11)).
- String and delta-overflow errors give the full path of fields inside objects and lists, for example `owner.name`, `items[].name` or `tags[]`.

## 0.1.0-preview.3 (2026-12-23)

### Changed (breaking)
All packages have new names, because Acanthus is now a brand and CCF is its first product. Only names change: the types, their members, the settings and the wire format are the same, so old and new versions work together over HTTP.

| Until 0.1.0-preview.2 | Now |
| --- | --- |
| `Acanthus.Core` (namespace `Acanthus`) | `Acanthus.Ccf.Core` (namespace `Acanthus.Ccf`) |
| `Acanthus.AspNetCore` | `Acanthus.Ccf.AspNetCore` |
| `Acanthus.Client` | `Acanthus.Ccf.Client` |
| `Acanthus.Scalar` | `Acanthus.Ccf.Scalar` |
| `@acanthus/client` | `@acanthus/ccf-client` |
| `@acanthus/typegen` (command `acanthus-typegen`) | `@acanthus/ccf-typegen` (command `acanthus-ccf-typegen`) |

To move: remove the old packages, add the new ones, then change the `using` and `import` lines. Do not reference old and new packages in the same project, because both define the same types. If you filter the logs of the .NET client by category, change `Acanthus.Client` to `Acanthus.Ccf.Client`; the server category stays `Ccf`.

The repository moved to [`Acanthus-Dev/Ccf`](https://github.com/Acanthus-Dev/Ccf); the old address redirects.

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
