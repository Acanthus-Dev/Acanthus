# @acanthus/ccf-typegen

`acanthus-ccf-typegen` turns a CCF schema (a file or a URL) into TypeScript interfaces for use with `@acanthus/ccf-client`.

**Preview:** `npm install @acanthus/ccf-typegen`. The API may still change. To build it from source instead, see the [repository](https://github.com/Acanthus-Dev/Acanthus#readme).

```bash
npx @acanthus/ccf-typegen schema-Product.json -o product.ts   # installs the `acanthus-ccf-typegen` command
```

It depends on `@acanthus/ccf-client` to parse and verify the schema. Names: the root is the PascalCase schema name, nested objects are `<Parent><Field>`, object-list elements are `<Parent><Field>Item`. `int64`/`uint64` fields are typed `number` (the client's default; see its README for `bigint`).
