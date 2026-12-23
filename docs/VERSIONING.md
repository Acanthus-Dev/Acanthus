# Versioning policy

## Wire format

- The **format version stays 1** (the version byte of the header, SPEC §4.1). A reader that sees another version fails with `UnsupportedVersion`.
- Format evolution happens through **features**, advertised by the client in `Accept: application/vnd.ccf; features=<letters>` and recorded in the header flags only where SPEC says so. A new feature adds a new **letter** and new encodings that a server may use only when the client listed that letter. It never changes the meaning of an existing encoding, mode byte, flag, error code, the media type or the schema canonical form.
- A change that cannot be expressed as an opt-in feature would need format version 2 and is out of scope of this policy; it requires an owner decision and a new set of golden vectors.
- `docs/SPEC.md` is normative. Clarifications that do not change the wire format are appended to SPEC §14 and numbered (v1.0.1 added rules 1–8). The golden vectors in `test-vectors/` change only by adding new files for new features.
- A schema id is the first 4 bytes of SHA-256 of the canonical schema JSON, so it changes exactly when the schema changes; it is not a version number.

## Packages

All packages follow **SemVer 2.0**, and `Acanthus.Ccf.Core`, `Acanthus.Ccf.AspNetCore`, `Acanthus.Ccf.Client`, `Acanthus.Ccf.Scalar` (NuGet) and `@acanthus/ccf-client`, `@acanthus/ccf-typegen` (npm) are released together with one version number.

- `0.x`: the public API may still change in minor releases; each release notes the changes. Wire compatibility is not affected: any `0.x` reader and writer interoperate on format version 1, feature `d`.
- From `1.0.0`: breaking changes to the public API only in a major release; new features and options in minor releases; fixes in patch releases. `EnablePackageValidation` (NuGet) guards against accidental breaks once a baseline version exists.
- A package supports every format feature it lists in its README; a reader never needs to be newer than the server unless the server uses a feature the client advertised, which the client controls.
- Supported runtimes: .NET 10 (`net10.0`; net8.0 was dropped before the first release because it reaches end of support in November 2026); Node 20+ and current browsers. Dropping a runtime is a minor release in `0.x` and a major release afterwards.
- `@acanthus/ccf-typegen` depends on the exact same `@acanthus/ccf-client` version.

## Releasing to nuget.org

`.github/workflows/release.yml` publishes the four NuGet packages when a version tag is pushed. The npm packages are not published by it.

One-time setup:

1. On nuget.org, under **Trusted Publishing**, add a policy: repository owner `Acanthus-Dev`, repository `Ccf`, workflow file `release.yml`, environment `nuget`. The policy names the repository, so update it if the repository is renamed.
2. In the GitHub repository settings, create the environment `nuget` **with required reviewers** before pushing the first tag. GitHub creates a missing environment by itself, without reviewers.
3. Add the repository variable `NUGET_USER` with the nuget.org profile name (not an email address).

Each release:

1. Set `VersionPrefix` in `dotnet/src/Directory.Build.props` (and the version of the npm packages, which share the number) and merge to `main`.
2. Tag that commit and push the tag: `git tag v0.1.0 && git push origin v0.1.0`. A pre-release adds a suffix, such as `v0.1.0-preview.1`; the part before it must still equal `VersionPrefix`.
3. The workflow checks the tag, builds, tests and packs. Approve the `publish` job to push to nuget.org.

The npm packages are published by hand, from the tagged commit, by a member of the `acanthus` organization on npm. The client goes first, because typegen depends on it:

```bash
cd js && npm ci && npm run build && npm test
npm publish --workspace packages/client --tag latest    # npm asks for an explicit tag on pre-releases
npm publish --workspace packages/typegen --tag latest
```

npm may hold an upload as *staged* until a maintainer approves it with two-factor authentication, on npmjs.com or with `npm stage approve <stage-id>`. Until then a new package shows only an empty `0.0.0-stage` version. The release is done when `npm view @acanthus/ccf-client dist-tags` shows the new version as `latest`.

Use `--tag next` for a pre-release once a stable version exists.

A published version cannot be replaced, only unlisted; fix a bad release with a new version.
