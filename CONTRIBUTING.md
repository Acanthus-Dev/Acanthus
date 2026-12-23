# Contributing to Acanthus

Thank you for helping. Bug reports, benchmark results on real data and documentation fixes are as welcome as code.

## Before you start

- For anything larger than a small fix, open an issue first so we can agree on the approach.
- Good first tasks are drafted in [`docs/good-first-issues.md`](docs/good-first-issues.md).

## What cannot change

- **The wire format.** [`docs/SPEC.md`](docs/SPEC.md) is normative and frozen at version 1: no changes to encodings, error codes, the media type or the canonical form of schemas.
- **The golden vectors.** Never edit, delete or regenerate files in [`test-vectors/`](test-vectors/README.md). If your code disagrees with a vector, assume the code is wrong. If you are sure the vector contradicts the spec, open an issue.
- **Dependencies.** `Acanthus.Ccf.Core` uses only the .NET base class library and `@acanthus/ccf-client` has no runtime dependencies. Ask before adding a dependency to any package.
- Settled design decisions are listed in [`docs/DECISIONS.md`](docs/DECISIONS.md). Compression, encryption and request bodies are out of scope.

## Build and test

.NET 10 SDK:

```bash
cd dotnet
dotnet build
dotnet test
```

Node 20 or later:

```bash
cd js
npm install
npm run build
npm test
```

Both test runs include the conformance vectors and a short decoder fuzz run. To run only the vectors: `dotnet test --filter "Category=Conformance"` and `npm run test:conformance`.

CI also runs browser tests and an end-to-end test of the TypeScript client against the .NET sample. The commands are in [`CLAUDE.md`](CLAUDE.md), which also lists the coding conventions.

## Pull requests

- Keep each pull request to one topic.
- A bug fix comes with a test that failed before the fix.
- Warnings are errors, and public APIs need XML documentation comments.
- Avoid LINQ, boxing and per-value reflection in the encoder and decoder. For a performance change, include before and after numbers from `dotnet/benchmarks/Acanthus.Ccf.Benchmarks`.
- Never publish an estimated number: figures in the documentation come from a run that others can repeat.
- Update the documentation and [`CHANGELOG.md`](CHANGELOG.md) when behaviour changes.

The pull request needs the CI check `required` to pass.

## Security

Decoders read untrusted input. If you find a payload that causes a hang, an unbounded allocation or an unexpected exception, please do not put it in a public issue. Use **Report a vulnerability** on the repository's Security tab, if it is available; otherwise open an issue that asks for a private contact without giving details.

## License

Contributions are accepted under the [MIT license](LICENSE).
