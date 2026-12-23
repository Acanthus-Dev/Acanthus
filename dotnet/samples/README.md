# Samples

You need the .NET 10 SDK. Run both commands from the `dotnet/` folder, in two terminals:

```bash
dotnet run --project samples/Acanthus.Ccf.SampleApi       # 1. the API, on http://localhost:5000
dotnet run --project samples/Acanthus.Ccf.SampleClient    # 2. the console client
```

The client calls `GET /products/large` (10,000 generated products) without an `Accept` header and then with `Accept: application/vnd.ccf; features=d`, prints both sizes, and checks that both responses hold the same data.

## Without the .NET client

```bash
curl -i 'http://localhost:5000/products/large?count=3'                                          # JSON, as for any client
curl -i 'http://localhost:5000/products/large?count=3' -H 'Accept: application/vnd.ccf; features=d' --output -   # CCF (binary)
```

## In the browser (Scalar)

Open <http://localhost:5000/scalar/v1>, pick `GET /products/large`, set the `accept` header to `application/vnd.ccf`, switch the **CCF decode** toggle (bottom right) on and send. Scalar shows the decoded JSON; with the toggle off it shows the raw binary response.

## More

`Acanthus.Ccf.SampleApi` also has nested orders (`/orders`), every scalar type (`/all-types`), a type CCF cannot express that stays JSON (`/unsupported`), and an optional SQL Server scenario with about 116,000 rows (`--Locations:Enabled=true`, see `CLAUDE.md`).
