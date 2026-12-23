# @acanthus/typegen

`acanthus-typegen` turns a CCF schema (a file or a URL) into TypeScript interfaces for use with `@acanthus/client`.

> **Not on npm yet.** Build it from the repository: `cd js && npm install && npm run build && npm pack --workspace packages/typegen`, then install the `.tgz` file together with the one from `packages/client`.

```bash
npx @acanthus/typegen schema-Product.json -o product.ts   # installs the `acanthus-typegen` command
```

It depends on `@acanthus/client` to parse and verify the schema. Names: the root is the PascalCase schema name, nested objects are `<Parent><Field>`, object-list elements are `<Parent><Field>Item`. `int64`/`uint64` fields are typed `number` (the client's default; see its README for `bigint`).
