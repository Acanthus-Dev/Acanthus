# Benchmarks

Measured on 2026-12-23. Every figure comes from a run of the code in this repository; nothing is estimated.

## Summary

**CCF is the smallest format in these tests from 10 rows up, compressed or not (it ties with MessagePack for 10 mostly unique rows with gzip). From 10 rows up it also decodes faster than JSON in .NET. It is not the fastest format to encode, and it does not make browsers parse faster.**

At 1,000 rows:

- **Size, no compression:** CCF is 8 % of the JSON size on repetitive strings, 8 % with many nulls, 19 % on numbers and 70 % on mostly unique strings.
- **Size, Brotli on everything:** CCF is 40 %, 41 %, 57 % and 82 % of the JSON size on the same data.
- **Server time, encode plus Brotli:** CCF takes the least of the four formats on all four shapes, because there is less to compress.
- **Encode alone:** MessagePack is the fastest or level with Protobuf. CCF is slower than both on every shape.

## When not to use CCF

- **One object or a very short list.** One row saves 34 to 84 bytes against JSON, but the first request also fetches the schema (207 to 438 bytes), so the first request is larger than JSON. The saving pays that back only after 5 to 7 requests. MessagePack and Protobuf are smaller than CCF for one row in every shape. Encoding one row takes 3 to 9 times as long as JSON, although that is about 1 µs.
- **Mostly unique text, when you send CCF uncompressed.** CCF does not compress text. At 10,000 rows, uncompressed CCF is 2.9 times the size of JSON with gzip or Brotli. Compress CCF as well and it is smaller than JSON again (81 % with Brotli).
- **Mostly unique text, when encoding time matters most.** This is the worst case found: encoding 10,000 rows takes 4.8 ms, against 1.3 ms for JSON and 0.5 ms for MessagePack. The encoder first tries a dictionary for each text column and then gives up. A client that does not ask for dictionary mode avoids this, and then it takes 3.1 ms.
- **Raw encoding speed is all you need.** MessagePack and Protobuf both encoded faster than CCF in every case.
- **Decoding speed between .NET services.** MessagePack decoded faster than CCF everywhere except on repetitive strings at 1,000 rows and above.
- **Tight memory on the server.** CCF builds the whole response in memory first so that it can still fall back to JSON. It allocated up to 2.9 MB for 10,000 rows here. The other formats wrote straight into a reused buffer.
- **You want browsers to parse faster.** In Chromium, `JSON.parse` was faster than CCF on both product sets and 5 times as fast on mostly unique text. CCF was faster only on the nested orders. In a browser the gain is fewer bytes, not less parsing time.
- **You need many languages, or a format people can read.** CCF has a .NET and a TypeScript implementation only.

## Hardware and software

| | |
| --- | --- |
| Machine | 4 virtual cores of an Intel Xeon at 2.10 GHz, 15 GB memory, Ubuntu 24.04.5, shared cloud VM |
| .NET | SDK 10.0.116, runtime 10.0.16, Release |
| Tools | BenchmarkDotNet 0.15.8 with `MemoryDiagnoser` |
| Compared packages | System.Text.Json 10.0.16 (in the runtime, source-generated), MessagePack 4.1.2, Google.Protobuf 3.37.1 |
| JavaScript | Node 22.24.0, Chromium 159 |

A shared VM is noisy, so read the ratios and not small differences. The runs were spread over about an hour, with one restart of the VM between the encode/decode runs and the compression runs.

## Reproduce

.NET 10 SDK, from the `dotnet/` folder. The timed runs take about 50 minutes here.

```bash
B="dotnet run -c Release --project benchmarks/Acanthus.Ccf.Benchmarks --"
$B matrix-sizes                                          # sizes and round-trip checks, a few seconds
$B --filter "*Matrix*"                                   # five formats, four shapes, four row counts
$B matrix-report                                         # print the time tables below
$B --filter "*Decode_*" "*Encode_*"                      # the 500 and 5,000-row sets
$B export                                                # their size tables, and the input for JavaScript
cd ../js && npm install && npm run build && npm run bench && npm run bench:browser
```

## Method

- **Data shapes.** Generated with the fixed seed 20261223 (`Matrix/MatrixData.cs`):
  - *Repetitive*: id, four text columns with 3 to 40 distinct values, price, quantity.
  - *Unique*: id and four text columns, almost every value distinct. The words come from a list of 26, so this text compresses better than real prose would.
  - *Numeric*: id, timestamp, two integers, a decimal, two rounded doubles, a flag.
  - *Nulls*: id and seven columns that are null in about 70 % of the rows.
- **Round trips.** Every format is decoded and compared with the source rows before anything is measured, before and after compression. A mismatch stops the run.
- **CCF** is measured with dictionary mode (feature `d`, what the clients ask for) and without it (*plain*). Ids and the numeric timestamp carry `[CcfDelta]`, and prices `[CcfDecimal(2)]`; the attributes are optional.
- **JSON** uses camelCase names and writes nulls, as ASP.NET Core does by default.
- **MessagePack** uses integer keys and its standard options, which write a `decimal` as text.
- **Protobuf** stores prices as scaled integers and times as milliseconds, which is compact. It encodes from and decodes to its generated classes; the time to copy to and from your own classes is **not** included.
- **Encode** writes into a reused buffer. **Decode** goes from bytes to a list of objects.
- **Compression** uses `CompressionLevel.Optimal` for every format, for gzip and for Brotli. It is timed separately, on payloads that are already encoded. ASP.NET Core's own default is `Fastest`, which compresses less.
- **Encode and decode:** 10 warm-up and 12 measured iterations of 250 ms. **Compression:** 4 and 12 iterations of 100 ms.
- In 13 of the 480 cases, all but one of them with 1 or 10 rows, the standard deviation was above 10 % of the mean.

## Size

**CCF sizes do not include the schema.** MessagePack and Protobuf sizes do not include theirs either (it is compiled into the client). HTTP headers are not counted.

**Uncompressed, bytes, schema not included**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 60 | 60 | 119 | 45 | 46 |
| Repetitive | 10 | 382 | 427 | 1,235 | 488 | 503 |
| Repetitive | 1,000 | 10,444 | 40,948 | 123,807 | 48,678 | 50,779 |
| Repetitive | 10,000 | 98,540 | 410,135 | 1,240,289 | 487,887 | 508,758 |
| Unique | 1 | 144 | 144 | 178 | 129 | 133 |
| Unique | 10 | 1,206 | 1,206 | 1,713 | 1,223 | 1,267 |
| Unique | 1,000 | 120,851 | 120,851 | 173,822 | 124,690 | 129,328 |
| Unique | 10,000 | 1,196,317 | 1,196,317 | 1,727,288 | 1,234,880 | 1,281,002 |
| Numeric | 1 | 57 | 57 | 141 | 49 | 49 |
| Numeric | 10 | 298 | 298 | 1,393 | 470 | 495 |
| Numeric | 1,000 | 26,931 | 26,931 | 139,816 | 46,903 | 48,745 |
| Numeric | 10,000 | 268,926 | 268,926 | 1,398,750 | 468,959 | 488,964 |
| Nulls | 1 | 34 | 34 | 116 | 12 | 5 |
| Nulls | 10 | 131 | 131 | 1,224 | 191 | 146 |
| Nulls | 1,000 | 10,193 | 11,984 | 124,069 | 22,018 | 17,316 |
| Nulls | 10,000 | 103,518 | 122,209 | 1,244,530 | 223,320 | 176,804 |

**Gzip (`CompressionLevel.Optimal`), bytes, schema not included**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 80 | 80 | 126 | 66 | 66 |
| Repetitive | 10 | 309 | 312 | 388 | 345 | 354 |
| Repetitive | 1,000 | 7,172 | 10,468 | 15,219 | 13,695 | 14,035 |
| Repetitive | 10,000 | 60,683 | 87,866 | 145,448 | 127,258 | 134,547 |
| Unique | 1 | 143 | 143 | 152 | 129 | 132 |
| Unique | 10 | 590 | 590 | 618 | 589 | 629 |
| Unique | 1,000 | 35,755 | 35,755 | 41,328 | 40,596 | 43,902 |
| Unique | 10,000 | 337,473 | 337,473 | 406,606 | 398,048 | 430,698 |
| Numeric | 1 | 80 | 80 | 135 | 72 | 68 |
| Numeric | 10 | 299 | 299 | 419 | 437 | 396 |
| Numeric | 1,000 | 17,075 | 17,075 | 29,835 | 27,526 | 26,002 |
| Numeric | 10,000 | 150,734 | 150,734 | 293,897 | 262,885 | 253,415 |
| Nulls | 1 | 38 | 38 | 98 | 28 | 25 |
| Nulls | 10 | 134 | 134 | 257 | 154 | 157 |
| Nulls | 1,000 | 6,086 | 6,401 | 13,598 | 10,457 | 9,931 |
| Nulls | 10,000 | 54,627 | 57,268 | 134,978 | 100,746 | 96,380 |

**Brotli (`CompressionLevel.Optimal`), bytes, schema not included**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 64 | 64 | 98 | 49 | 50 |
| Repetitive | 10 | 293 | 298 | 355 | 329 | 335 |
| Repetitive | 1,000 | 6,499 | 10,479 | 16,283 | 15,120 | 14,696 |
| Repetitive | 10,000 | 57,950 | 96,151 | 157,849 | 145,242 | 141,938 |
| Unique | 1 | 121 | 121 | 136 | 113 | 114 |
| Unique | 10 | 568 | 568 | 597 | 582 | 619 |
| Unique | 1,000 | 37,405 | 37,405 | 45,896 | 43,710 | 46,019 |
| Unique | 10,000 | 339,085 | 339,085 | 418,864 | 406,208 | 434,282 |
| Numeric | 1 | 61 | 61 | 113 | 53 | 53 |
| Numeric | 10 | 298 | 298 | 372 | 449 | 385 |
| Numeric | 1,000 | 16,264 | 16,264 | 28,730 | 29,386 | 26,941 |
| Numeric | 10,000 | 151,268 | 151,268 | 276,120 | 259,214 | 258,980 |
| Nulls | 1 | 26 | 26 | 89 | 16 | 9 |
| Nulls | 10 | 128 | 128 | 250 | 162 | 143 |
| Nulls | 1,000 | 5,784 | 6,237 | 14,051 | 10,893 | 10,318 |
| Nulls | 10,000 | 51,208 | 54,903 | 137,303 | 101,211 | 100,695 |

## The schema: first request and later requests

A client fetches a schema once, with a second HTTP request, and caches it. *First* adds the schema to the response; *Cached* is every later request. The extra request also costs a round trip and its headers, which these numbers leave out. *First gzip* assumes the server compresses the schema response too.

**CCF totals with the schema fetch**

| Shape | Rows | Schema | Schema gzip | Cached: CCF dict | First: CCF dict + schema | JSON | Cached gzip | First gzip | JSON gzip |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 310 | 164 | 60 | 370 | 119 | 80 | 244 | 126 |
| Repetitive | 10 | 310 | 164 | 382 | 692 | 1,235 | 309 | 473 | 388 |
| Repetitive | 1,000 | 310 | 164 | 10,444 | 10,754 | 123,807 | 7,172 | 7,336 | 15,219 |
| Repetitive | 10,000 | 310 | 164 | 98,540 | 98,850 | 1,240,289 | 60,683 | 60,847 | 145,448 |
| Unique | 1 | 207 | 119 | 144 | 351 | 178 | 143 | 262 | 152 |
| Unique | 10 | 207 | 119 | 1,206 | 1,413 | 1,713 | 590 | 709 | 618 |
| Unique | 1,000 | 207 | 119 | 120,851 | 121,058 | 173,822 | 35,755 | 35,874 | 41,328 |
| Unique | 10,000 | 207 | 119 | 1,196,317 | 1,196,524 | 1,727,288 | 337,473 | 337,592 | 406,606 |
| Numeric | 1 | 338 | 169 | 57 | 395 | 141 | 80 | 249 | 135 |
| Numeric | 10 | 338 | 169 | 298 | 636 | 1,393 | 299 | 468 | 419 |
| Numeric | 1,000 | 338 | 169 | 26,931 | 27,269 | 139,816 | 17,075 | 17,244 | 29,835 |
| Numeric | 10,000 | 338 | 169 | 268,926 | 269,264 | 1,398,750 | 150,734 | 150,903 | 293,897 |
| Nulls | 1 | 438 | 191 | 34 | 472 | 116 | 38 | 229 | 98 |
| Nulls | 10 | 438 | 191 | 131 | 569 | 1,224 | 134 | 325 | 257 |
| Nulls | 1,000 | 438 | 191 | 10,193 | 10,631 | 124,069 | 6,086 | 6,277 | 13,598 |
| Nulls | 10,000 | 438 | 191 | 103,518 | 103,956 | 1,244,530 | 54,627 | 54,818 | 134,978 |

## Totals with compression

**Server total: encode + Gzip, µs** (sum of the two means)

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 6.05 | 5.62 | 6.12 | 4.64 | 4.54 |
| Repetitive | 10 | 13.3 | 12.8 | 13.4 | 11.5 | 11.5 |
| Repetitive | 1,000 | 305 | 861 | 1,452 | 1,345 | 945 |
| Repetitive | 10,000 | 4,766 | 12,120 | 16,064 | 16,344 | 11,344 |
| Unique | 1 | 7.53 | 7.19 | 6.76 | 5.88 | 6.21 |
| Unique | 10 | 18.5 | 16.5 | 17.1 | 14.9 | 15.3 |
| Unique | 1,000 | 4,579 | 4,315 | 5,942 | 5,501 | 5,645 |
| Unique | 10,000 | 51,103 | 49,678 | 63,039 | 61,811 | 61,890 |
| Numeric | 1 | 5.53 | 5.57 | 6.40 | 4.64 | 4.97 |
| Numeric | 10 | 14.8 | 14.6 | 15.4 | 14.4 | 14.9 |
| Numeric | 1,000 | 735 | 739 | 3,480 | 2,061 | 2,368 |
| Numeric | 10,000 | 13,663 | 13,191 | 38,360 | 23,925 | 26,756 |
| Nulls | 1 | 4.87 | 4.58 | 5.40 | 3.23 | 3.02 |
| Nulls | 10 | 8.93 | 8.43 | 14.0 | 8.24 | 7.36 |
| Nulls | 1,000 | 288 | 321 | 1,459 | 948 | 465 |
| Nulls | 10,000 | 4,769 | 5,226 | 15,859 | 14,801 | 9,056 |

**Client total: Gzip decompress + decode, µs** (sum of the two means)

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 1.68 | 1.65 | 3.14 | 0.94 | 1.03 |
| Repetitive | 10 | 4.39 | 4.79 | 9.99 | 5.29 | 3.93 |
| Repetitive | 1,000 | 118 | 274 | 685 | 261 | 270 |
| Repetitive | 10,000 | 1,186 | 3,316 | 7,002 | 3,067 | 4,025 |
| Unique | 1 | 1.94 | 1.93 | 3.23 | 1.31 | 1.49 |
| Unique | 10 | 8.55 | 9.44 | 10.9 | 7.11 | 7.97 |
| Unique | 1,000 | 590 | 598 | 885 | 563 | 672 |
| Unique | 10,000 | 6,330 | 6,254 | 10,612 | 6,210 | 11,490 |
| Numeric | 1 | 1.40 | 1.35 | 3.19 | 0.76 | 1.11 |
| Numeric | 10 | 3.80 | 3.92 | 11.1 | 3.42 | 3.23 |
| Numeric | 1,000 | 192 | 198 | 924 | 351 | 295 |
| Numeric | 10,000 | 2,154 | 2,133 | 8,831 | 3,630 | 3,387 |
| Nulls | 1 | 1.56 | 1.67 | 1.85 | 0.65 | 0.65 |
| Nulls | 10 | 3.14 | 3.10 | 8.09 | 2.00 | 1.99 |
| Nulls | 1,000 | 165 | 168 | 627 | 154 | 123 |
| Nulls | 10,000 | 2,113 | 2,266 | 6,387 | 2,212 | 2,278 |

**Server total: encode + Brotli, µs** (sum of the two means)

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 10.3 | 9.51 | 9.88 | 8.91 | 8.94 |
| Repetitive | 10 | 21.1 | 20.6 | 23.4 | 19.1 | 19.9 |
| Repetitive | 1,000 | 227 | 574 | 893 | 703 | 630 |
| Repetitive | 10,000 | 2,494 | 5,531 | 12,179 | 7,518 | 6,836 |
| Unique | 1 | 13.1 | 12.1 | 11.9 | 11.5 | 11.7 |
| Unique | 10 | 29.4 | 29.2 | 31.1 | 28.3 | 32.5 |
| Unique | 1,000 | 1,510 | 1,367 | 2,048 | 1,779 | 1,940 |
| Unique | 10,000 | 20,395 | 18,931 | 31,414 | 25,636 | 27,920 |
| Numeric | 1 | 8.82 | 8.51 | 10.5 | 7.79 | 9.84 |
| Numeric | 10 | 17.6 | 17.1 | 27.1 | 18.7 | 22.0 |
| Numeric | 1,000 | 526 | 511 | 1,820 | 875 | 999 |
| Numeric | 10,000 | 4,686 | 4,425 | 27,151 | 9,243 | 9,232 |
| Nulls | 1 | 5.74 | 5.90 | 10.3 | 4.61 | 4.48 |
| Nulls | 10 | 14.5 | 15.8 | 22.2 | 13.5 | 12.1 |
| Nulls | 1,000 | 294 | 310 | 978 | 423 | 390 |
| Nulls | 10,000 | 2,963 | 3,204 | 13,607 | 4,694 | 4,271 |

**Client total: Brotli decompress + decode, µs** (sum of the two means)

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 1.33 | 1.28 | 2.37 | 0.69 | 0.77 |
| Repetitive | 10 | 5.35 | 5.71 | 9.02 | 4.48 | 5.00 |
| Repetitive | 1,000 | 113 | 272 | 623 | 228 | 264 |
| Repetitive | 10,000 | 1,042 | 3,181 | 6,234 | 2,603 | 3,561 |
| Unique | 1 | 2.73 | 2.69 | 2.91 | 2.21 | 2.33 |
| Unique | 10 | 8.10 | 9.10 | 10.0 | 6.67 | 7.67 |
| Unique | 1,000 | 523 | 530 | 779 | 457 | 554 |
| Unique | 10,000 | 4,976 | 5,026 | 8,854 | 4,469 | 9,400 |
| Numeric | 1 | 1.26 | 1.26 | 2.53 | 0.67 | 0.83 |
| Numeric | 10 | 4.60 | 4.56 | 9.96 | 5.07 | 5.01 |
| Numeric | 1,000 | 188 | 189 | 779 | 302 | 269 |
| Numeric | 10,000 | 1,922 | 1,921 | 7,103 | 2,805 | 3,042 |
| Nulls | 1 | 2.31 | 2.30 | 2.72 | 0.65 | 0.67 |
| Nulls | 10 | 4.15 | 4.15 | 7.39 | 3.09 | 2.66 |
| Nulls | 1,000 | 165 | 172 | 563 | 151 | 140 |
| Nulls | 10,000 | 2,044 | 2,209 | 5,687 | 1,912 | 2,147 |

## Encode and decode alone

**Encode, mean time in µs**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 1.14 | 0.78 | 0.16 | 0.08 | 0.07 |
| Repetitive | 10 | 3.32 | 2.49 | 1.61 | 0.57 | 0.69 |
| Repetitive | 1,000 | 111 | 207 | 186 | 60.4 | 86.1 |
| Repetitive | 10,000 | 1,624 | 2,328 | 1,818 | 808 | 1,186 |
| Unique | 1 | 1.07 | 0.62 | 0.12 | 0.05 | 0.09 |
| Unique | 10 | 3.12 | 1.89 | 1.08 | 0.34 | 0.94 |
| Unique | 1,000 | 346 | 203 | 114 | 30.3 | 116 |
| Unique | 10,000 | 4,828 | 3,085 | 1,289 | 508 | 1,483 |
| Numeric | 1 | 0.87 | 0.87 | 0.29 | 0.06 | 0.07 |
| Numeric | 10 | 1.96 | 1.92 | 2.69 | 0.40 | 0.62 |
| Numeric | 1,000 | 103 | 102 | 318 | 39.4 | 67.0 |
| Numeric | 10,000 | 1,268 | 1,238 | 3,083 | 449 | 658 |
| Nulls | 1 | 0.95 | 1.00 | 0.19 | 0.03 | 0.02 |
| Nulls | 10 | 1.90 | 1.74 | 1.94 | 0.21 | 0.24 |
| Nulls | 1,000 | 117 | 116 | 248 | 26.8 | 26.3 |
| Nulls | 10,000 | 1,769 | 1,799 | 2,524 | 449 | 623 |

**Encode, allocated KB**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 2.5 | 1.3 | 0.0 | 0.0 | 0.0 |
| Repetitive | 10 | 4.2 | 2.0 | 0.0 | 0.0 | 0.0 |
| Repetitive | 1,000 | 80.1 | 72.0 | 0.0 | 0.0 | 0.0 |
| Repetitive | 10,000 | 812.7 | 804.5 | 0.0 | 0.0 | 0.0 |
| Unique | 1 | 2.2 | 1.0 | 0.0 | 0.0 | 0.0 |
| Unique | 10 | 4.1 | 1.6 | 0.0 | 0.0 | 0.0 |
| Unique | 1,000 | 276.4 | 56.1 | 0.0 | 0.0 | 0.0 |
| Unique | 10,000 | 2,924.2 | 647.8 | 0.0 | 0.0 | 0.0 |
| Numeric | 1 | 1.4 | 1.4 | 0.0 | 0.0 | 0.0 |
| Numeric | 10 | 2.2 | 2.2 | 0.0 | 0.0 | 0.0 |
| Numeric | 1,000 | 73.2 | 73.2 | 0.0 | 0.0 | 0.0 |
| Numeric | 10,000 | 814.5 | 814.4 | 0.0 | 0.0 | 0.0 |
| Nulls | 1 | 1.7 | 1.7 | 0.0 | 0.0 | 0.0 |
| Nulls | 10 | 3.0 | 2.5 | 0.0 | 0.0 | 0.0 |
| Nulls | 1,000 | 95.4 | 80.2 | 0.0 | 0.0 | 0.0 |
| Nulls | 10,000 | 1,016.3 | 883.1 | 0.0 | 0.0 | 0.0 |

**Decode, mean time in µs**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 0.78 | 0.74 | 0.63 | 0.14 | 0.22 |
| Repetitive | 10 | 2.24 | 2.53 | 5.34 | 1.20 | 1.57 |
| Repetitive | 1,000 | 75.1 | 198 | 516 | 119 | 156 |
| Repetitive | 10,000 | 701 | 2,417 | 5,027 | 1,461 | 2,582 |
| Unique | 1 | 0.63 | 0.63 | 0.59 | 0.15 | 0.26 |
| Unique | 10 | 2.51 | 3.51 | 4.28 | 1.18 | 1.80 |
| Unique | 1,000 | 227 | 232 | 422 | 122 | 191 |
| Unique | 10,000 | 2,519 | 2,508 | 5,771 | 1,478 | 6,230 |
| Numeric | 1 | 0.73 | 0.73 | 0.70 | 0.10 | 0.22 |
| Numeric | 10 | 1.62 | 1.57 | 5.74 | 0.74 | 0.80 |
| Numeric | 1,000 | 91.5 | 92.7 | 559 | 78.8 | 72.1 |
| Numeric | 10,000 | 960 | 959 | 5,025 | 766 | 1,042 |
| Nulls | 1 | 0.88 | 0.89 | 0.53 | 0.08 | 0.12 |
| Nulls | 10 | 1.91 | 1.93 | 4.29 | 0.58 | 0.61 |
| Nulls | 1,000 | 128 | 129 | 463 | 67.7 | 61.2 |
| Nulls | 10,000 | 1,691 | 1,801 | 4,483 | 983 | 1,349 |

**Decode, allocated KB**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 1.5 | 1.5 | 0.8 | 0.3 | 0.5 |
| Repetitive | 10 | 4.0 | 4.4 | 3.2 | 2.5 | 2.8 |
| Repetitive | 1,000 | 144.8 | 318.6 | 256.0 | 247.2 | 255.7 |
| Repetitive | 10,000 | 1,410.5 | 3,177.9 | 2,652.2 | 2,473.6 | 2,651.9 |
| Unique | 1 | 1.4 | 1.4 | 0.9 | 0.5 | 0.7 |
| Unique | 10 | 5.3 | 5.3 | 4.5 | 3.9 | 4.3 |
| Unique | 1,000 | 442.8 | 442.8 | 396.1 | 387.2 | 403.5 |
| Unique | 10,000 | 4,393.5 | 4,393.5 | 4,024.4 | 3,845.8 | 4,102.2 |
| Numeric | 1 | 1.4 | 1.4 | 0.6 | 0.1 | 0.4 |
| Numeric | 10 | 2.7 | 2.7 | 1.6 | 0.9 | 1.2 |
| Numeric | 1,000 | 142.9 | 142.9 | 94.8 | 86.0 | 94.5 |
| Numeric | 10,000 | 1,417.3 | 1,417.3 | 1,038.0 | 859.4 | 1,037.7 |
| Nulls | 1 | 1.7 | 1.7 | 0.7 | 0.2 | 0.4 |
| Nulls | 10 | 3.6 | 3.6 | 2.1 | 1.5 | 1.5 |
| Nulls | 1,000 | 194.3 | 205.7 | 148.3 | 139.5 | 124.5 |
| Nulls | 10,000 | 1,927.9 | 2,047.6 | 1,576.3 | 1,397.7 | 1,341.6 |

## Compression alone

**Gzip compress alone, mean time in µs**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 4.91 | 4.83 | 5.96 | 4.57 | 4.47 |
| Repetitive | 10 | 10.0 | 10.3 | 11.8 | 10.9 | 10.8 |
| Repetitive | 1,000 | 194 | 654 | 1,266 | 1,285 | 859 |
| Repetitive | 10,000 | 3,142 | 9,792 | 14,246 | 15,537 | 10,158 |
| Unique | 1 | 6.46 | 6.57 | 6.63 | 5.83 | 6.12 |
| Unique | 10 | 15.3 | 14.6 | 16.0 | 14.6 | 14.4 |
| Unique | 1,000 | 4,233 | 4,112 | 5,828 | 5,471 | 5,529 |
| Unique | 10,000 | 46,275 | 46,593 | 61,751 | 61,303 | 60,406 |
| Numeric | 1 | 4.66 | 4.70 | 6.10 | 4.58 | 4.89 |
| Numeric | 10 | 12.8 | 12.7 | 12.7 | 14.0 | 14.3 |
| Numeric | 1,000 | 631 | 637 | 3,162 | 2,021 | 2,301 |
| Numeric | 10,000 | 12,395 | 11,953 | 35,276 | 23,475 | 26,098 |
| Nulls | 1 | 3.92 | 3.58 | 5.21 | 3.20 | 3.00 |
| Nulls | 10 | 7.02 | 6.69 | 12.1 | 8.02 | 7.12 |
| Nulls | 1,000 | 172 | 206 | 1,211 | 921 | 439 |
| Nulls | 10,000 | 3,000 | 3,427 | 13,335 | 14,352 | 8,434 |

**Gzip compress alone, allocated KB**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 0.7 | 0.7 | 0.7 | 0.7 | 0.7 |
| Repetitive | 10 | 1.4 | 1.4 | 1.5 | 1.5 | 1.5 |
| Repetitive | 1,000 | 14.6 | 34.9 | 39.5 | 38.0 | 38.4 |
| Repetitive | 10,000 | 179.7 | 334.2 | 646.5 | 372.7 | 636.7 |
| Unique | 1 | 0.7 | 0.7 | 0.7 | 0.7 | 0.7 |
| Unique | 10 | 1.8 | 1.8 | 1.8 | 1.8 | 1.8 |
| Unique | 1,000 | 155.3 | 155.3 | 160.8 | 160.1 | 163.3 |
| Unique | 10,000 | 1,346.0 | 1,346.0 | 1,413.6 | 1,405.2 | 1,437.1 |
| Numeric | 1 | 0.7 | 0.7 | 0.7 | 0.7 | 0.7 |
| Numeric | 10 | 1.4 | 1.4 | 1.5 | 1.5 | 1.5 |
| Numeric | 1,000 | 73.4 | 73.4 | 85.5 | 83.3 | 81.8 |
| Numeric | 10,000 | 651.7 | 651.7 | 1,303.5 | 1,273.2 | 751.9 |
| Nulls | 1 | 0.6 | 0.6 | 0.7 | 0.6 | 0.6 |
| Nulls | 10 | 0.7 | 0.7 | 1.4 | 0.7 | 0.7 |
| Nulls | 1,000 | 12.5 | 13.1 | 38.0 | 34.9 | 34.4 |
| Nulls | 10,000 | 173.8 | 176.3 | 636.3 | 346.8 | 342.6 |

**Gzip decompress alone, mean time in µs**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 0.90 | 0.91 | 2.51 | 0.80 | 0.81 |
| Repetitive | 10 | 2.15 | 2.26 | 4.65 | 4.09 | 2.36 |
| Repetitive | 1,000 | 42.8 | 75.9 | 170 | 142 | 114 |
| Repetitive | 10,000 | 485 | 900 | 1,974 | 1,606 | 1,442 |
| Unique | 1 | 1.31 | 1.30 | 2.64 | 1.16 | 1.22 |
| Unique | 10 | 6.04 | 5.93 | 6.57 | 5.93 | 6.17 |
| Unique | 1,000 | 363 | 366 | 463 | 441 | 481 |
| Unique | 10,000 | 3,811 | 3,746 | 4,842 | 4,732 | 5,260 |
| Numeric | 1 | 0.67 | 0.62 | 2.49 | 0.66 | 0.90 |
| Numeric | 10 | 2.19 | 2.35 | 5.35 | 2.68 | 2.42 |
| Numeric | 1,000 | 100 | 106 | 365 | 272 | 223 |
| Numeric | 10,000 | 1,194 | 1,175 | 3,806 | 2,865 | 2,345 |
| Nulls | 1 | 0.69 | 0.78 | 1.31 | 0.57 | 0.53 |
| Nulls | 10 | 1.23 | 1.17 | 3.80 | 1.41 | 1.37 |
| Nulls | 1,000 | 37.4 | 39.4 | 164 | 86.5 | 61.6 |
| Nulls | 10,000 | 421 | 465 | 1,903 | 1,230 | 929 |

**Gzip decompress alone, allocated KB**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Repetitive | 10 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Repetitive | 1,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Repetitive | 10,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Unique | 1 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Unique | 10 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Unique | 1,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Unique | 10,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Numeric | 1 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Numeric | 10 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Numeric | 1,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Numeric | 10,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Nulls | 1 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Nulls | 10 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Nulls | 1,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |
| Nulls | 10,000 | 0.3 | 0.3 | 0.3 | 0.3 | 0.3 |

**Brotli compress alone, mean time in µs**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 9.11 | 8.72 | 9.72 | 8.83 | 8.87 |
| Repetitive | 10 | 17.8 | 18.1 | 21.8 | 18.5 | 19.2 |
| Repetitive | 1,000 | 116 | 367 | 706 | 643 | 544 |
| Repetitive | 10,000 | 870 | 3,203 | 10,360 | 6,710 | 5,650 |
| Unique | 1 | 12.0 | 11.5 | 11.8 | 11.5 | 11.6 |
| Unique | 10 | 26.3 | 27.3 | 30.1 | 28.0 | 31.6 |
| Unique | 1,000 | 1,164 | 1,164 | 1,934 | 1,749 | 1,825 |
| Unique | 10,000 | 15,566 | 15,846 | 30,125 | 25,129 | 26,436 |
| Numeric | 1 | 7.95 | 7.63 | 10.3 | 7.73 | 9.76 |
| Numeric | 10 | 15.6 | 15.2 | 24.4 | 18.3 | 21.3 |
| Numeric | 1,000 | 423 | 410 | 1,502 | 836 | 932 |
| Numeric | 10,000 | 3,418 | 3,187 | 24,068 | 8,794 | 8,574 |
| Nulls | 1 | 4.79 | 4.90 | 10.1 | 4.58 | 4.46 |
| Nulls | 10 | 12.6 | 14.1 | 20.3 | 13.3 | 11.8 |
| Nulls | 1,000 | 177 | 195 | 730 | 396 | 363 |
| Nulls | 10,000 | 1,194 | 1,405 | 11,083 | 4,245 | 3,649 |

**Brotli compress alone, allocated KB**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 0.5 | 0.5 | 0.6 | 0.5 | 0.5 |
| Repetitive | 10 | 0.8 | 0.8 | 0.9 | 0.9 | 0.9 |
| Repetitive | 1,000 | 12.9 | 20.7 | 32.0 | 29.8 | 28.9 |
| Repetitive | 10,000 | 113.4 | 286.4 | 602.5 | 590.7 | 587.5 |
| Unique | 1 | 0.6 | 0.6 | 0.6 | 0.6 | 0.6 |
| Unique | 10 | 1.3 | 1.3 | 1.4 | 1.4 | 1.4 |
| Unique | 1,000 | 73.3 | 73.3 | 89.9 | 85.6 | 90.1 |
| Unique | 10,000 | 1,291.5 | 1,291.5 | 1,369.4 | 1,357.0 | 1,384.5 |
| Numeric | 1 | 0.5 | 0.5 | 0.6 | 0.5 | 0.5 |
| Numeric | 10 | 0.8 | 0.8 | 1.0 | 1.1 | 1.0 |
| Numeric | 1,000 | 32.0 | 32.0 | 56.4 | 57.6 | 52.9 |
| Numeric | 10,000 | 596.8 | 596.8 | 1,230.0 | 702.3 | 701.3 |
| Nulls | 1 | 0.5 | 0.5 | 0.6 | 0.5 | 0.5 |
| Nulls | 10 | 0.6 | 0.6 | 0.7 | 0.6 | 0.6 |
| Nulls | 1,000 | 11.5 | 12.4 | 27.7 | 21.5 | 20.4 |
| Nulls | 10,000 | 100.2 | 107.5 | 582.4 | 291.2 | 290.7 |

**Brotli decompress alone, mean time in µs**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 0.55 | 0.55 | 1.74 | 0.55 | 0.54 |
| Repetitive | 10 | 3.10 | 3.18 | 3.68 | 3.29 | 3.43 |
| Repetitive | 1,000 | 38.3 | 74.2 | 107 | 109 | 107 |
| Repetitive | 10,000 | 341 | 765 | 1,207 | 1,142 | 979 |
| Unique | 1 | 2.09 | 2.06 | 2.32 | 2.05 | 2.07 |
| Unique | 10 | 5.58 | 5.59 | 5.73 | 5.48 | 5.88 |
| Unique | 1,000 | 296 | 298 | 357 | 334 | 363 |
| Unique | 10,000 | 2,457 | 2,518 | 3,083 | 2,991 | 3,170 |
| Numeric | 1 | 0.53 | 0.53 | 1.84 | 0.56 | 0.62 |
| Numeric | 10 | 2.98 | 3.00 | 4.23 | 4.33 | 4.20 |
| Numeric | 1,000 | 96.8 | 96.0 | 220 | 223 | 197 |
| Numeric | 10,000 | 962 | 962 | 2,079 | 2,039 | 2,000 |
| Nulls | 1 | 1.43 | 1.41 | 2.19 | 0.58 | 0.55 |
| Nulls | 10 | 2.24 | 2.22 | 3.11 | 2.51 | 2.04 |
| Nulls | 1,000 | 37.1 | 42.6 | 99.8 | 82.8 | 79.0 |
| Nulls | 10,000 | 352 | 408 | 1,203 | 929 | 798 |

**Brotli decompress alone, allocated KB**

| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Repetitive | 10 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Repetitive | 1,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Repetitive | 10,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Unique | 1 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Unique | 10 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Unique | 1,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Unique | 10,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Numeric | 1 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Numeric | 10 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Numeric | 1,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Numeric | 10,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Nulls | 1 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Nulls | 10 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Nulls | 1,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |
| Nulls | 10,000 | 0.2 | 0.2 | 0.2 | 0.2 | 0.2 |

## 500 and 5,000 rows, with nested data

An older set of benchmarks, run again on the same machine. It adds the golden-vector products and nested orders, and it feeds the JavaScript benchmarks.

| Name | Rows | Shape |
| --- | ---: | --- |
| products-500 | 500 | the product list of the golden vectors v01/v02 |
| products-5k | 5,000 | the same type, about 300 distinct names |
| unique-strings-5k | 5,000 | name, email and note almost always unique |
| orders-5k | 5,000 | nullable customer, 0 to 8 order lines, optional tags |

### Size

| Dataset | Rows | JSON | JSON gzip -6 | JSON gzip fastest | JSON brotli 4 | JSON brotli fastest | JSON brotli 11 | CCF plain | CCF dictionary | CCF dict / gzip -6 | CCF dict / JSON |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| products-500 | 500 | 39,721 | 6,558 | 8,324 | 6,822 | 7,283 | 5,254 | 9,317 | 5,266 | 80 % | 13 % |
| products-5k | 5,000 | 402,516 | 64,197 | 83,864 | 69,928 | 75,663 | 49,709 | 95,583 | 43,917 | 68 % | 11 % |
| unique-strings-5k | 5,000 | 857,655 | 170,385 | 208,722 | 207,300 | 208,355 | 124,783 | 603,787 | 532,003 | 312 % | 62 % |
| orders-5k | 5,000 | 1,209,532 | 156,003 | 209,357 | 135,337 | 176,118 | 94,450 | 330,051 | 131,941 | 85 % | 11 % |

With HTTP compression applied to both (Content-Encoding; the CCF format itself is never compressed):

| Dataset | JSON gzip -6 | CCF dict gzip -6 | ratio | JSON brotli 4 | CCF dict brotli 4 | ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| products-500 | 6,558 | 3,749 | 57 % | 6,822 | 3,489 | 51 % |
| products-5k | 64,197 | 32,000 | 50 % | 69,928 | 30,773 | 44 % |
| unique-strings-5k | 170,385 | 143,123 | 84 % | 207,300 | 162,376 | 78 % |
| orders-5k | 156,003 | 87,238 | 56 % | 135,337 | 83,056 | 61 % |

JSON gzip -6 is `CompressionLevel.Optimal`, and "brotli 4" is `Optimal` for Brotli.

### .NET decode

3 warm-up and 15 measured iterations. Gzip and Brotli rows decompress into the deserializer, from `Optimal` payloads.

**products-500**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 45.49 μs | 0.885 μs | 0.24 | 77.14 KB |
| Ccf_Dictionary | 34.41 μs | 1.209 μs | 0.18 | 59.46 KB |
| Json_SourceGen | 188.42 μs | 5.965 μs | 1.00 | 59.55 KB |
| Json_Reflection | 196.68 μs | 4.917 μs | 1.04 | 59.55 KB |
| Json_Gzip_SourceGen | 266.59 μs | 19.493 μs | 1.42 | 59.86 KB |
| Json_Gzip_Reflection | 262.81 μs | 7.011 μs | 1.40 | 59.86 KB |
| Json_Brotli_SourceGen | 251.99 μs | 13.002 μs | 1.34 | 59.73 KB |

**products-5k**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 530.7 μs | 10.01 μs | 0.28 | 768.14 KB |
| Ccf_Dictionary | 332.7 μs | 21.47 μs | 0.17 | 525.38 KB |
| Json_SourceGen | 1,919.3 μs | 45.01 μs | 1.00 | 642.13 KB |
| Json_Reflection | 1,958.0 μs | 40.62 μs | 1.02 | 642.13 KB |
| Json_Gzip_SourceGen | 3,126.4 μs | 146.17 μs | 1.63 | 642.44 KB |
| Json_Gzip_Reflection | 3,121.5 μs | 123.17 μs | 1.63 | 642.44 KB |
| Json_Brotli_SourceGen | 2,734.8 μs | 121.21 μs | 1.43 | 642.31 KB |

**unique-strings-5k**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 1.373 ms | 0.0289 ms | 0.63 | 2.15 MB |
| Ccf_Dictionary | 1.138 ms | 0.0093 ms | 0.52 | 1.88 MB |
| Json_SourceGen | 2.191 ms | 0.0163 ms | 1.00 | 1.97 MB |
| Json_Reflection | 2.201 ms | 0.0277 ms | 1.00 | 1.97 MB |
| Json_Gzip_SourceGen | 4.517 ms | 0.0189 ms | 2.06 | 1.97 MB |
| Json_Gzip_Reflection | 4.534 ms | 0.0259 ms | 2.07 | 1.97 MB |
| Json_Brotli_SourceGen | 4.061 ms | 0.0812 ms | 1.85 | 1.97 MB |

**orders-5k**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 4.882 ms | 0.1363 ms | 0.57 | 4.08 MB |
| Ccf_Dictionary | 2.939 ms | 0.0802 ms | 0.34 | 2.85 MB |
| Json_SourceGen | 8.589 ms | 0.3786 ms | 1.00 | 3.5 MB |
| Json_Reflection | 8.836 ms | 0.1982 ms | 1.03 | 3.5 MB |
| Json_Gzip_SourceGen | 12.320 ms | 0.8674 ms | 1.44 | 3.5 MB |
| Json_Gzip_Reflection | 11.983 ms | 0.4505 ms | 1.40 | 3.5 MB |
| Json_Brotli_SourceGen | 10.431 ms | 0.4431 ms | 1.22 | 3.5 MB |

### .NET encode

Gzip and Brotli rows include serialization and use `CompressionLevel.Fastest`, so do not combine them with the sizes above. The JSON baselines of products-5k and unique-strings-5k were noisy in this run (see StdDev).

**products-500**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 54.76 μs | 0.893 μs | 0.85 | 29296 B |
| Ccf_Dictionary | 55.61 μs | 0.518 μs | 0.86 | 43672 B |
| Json_SourceGen | 65.25 μs | 7.146 μs | 1.01 | - |
| Json_Reflection | 111.82 μs | 28.260 μs | 1.73 | 312 B |
| Json_SourceGen_Gzip | 361.55 μs | 33.589 μs | 5.60 | 10568 B |
| Json_SourceGen_Brotli | 214.83 μs | 11.171 μs | 3.33 | 10456 B |

**products-5k**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 666.2 μs | 43.52 μs | 0.77 | 332272 B |
| Ccf_Dictionary | 570.8 μs | 22.52 μs | 0.66 | 362888 B |
| Json_SourceGen | 895.6 μs | 172.53 μs | 1.03 | - |
| Json_Reflection | 917.5 μs | 28.15 μs | 1.06 | 312 B |
| Json_SourceGen_Gzip | 3,364.5 μs | 97.96 μs | 3.88 | 101461 B |
| Json_SourceGen_Brotli | 2,759.6 μs | 180.31 μs | 3.18 | 101360 B |

**unique-strings-5k**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 1.651 ms | 0.1887 ms | 1.55 | 332272 B |
| Ccf_Dictionary | 2.437 ms | 0.1722 ms | 2.29 | 1202940 B |
| Json_SourceGen | 1.091 ms | 0.1639 ms | 1.02 | - |
| Json_Reflection | 1.344 ms | 0.2596 ms | 1.26 | 312 B |
| Json_SourceGen_Gzip | 8.534 ms | 0.8003 ms | 8.01 | 215048 B |
| Json_SourceGen_Brotli | 5.710 ms | 0.3192 ms | 5.36 | 644634 B |

**orders-5k**

| Method | Mean | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Ccf_Plain | 3.384 ms | 0.0241 ms | 1.29 | 1537435 B |
| Ccf_Dictionary | 2.992 ms | 0.0378 ms | 1.14 | 1582899 B |
| Json_SourceGen | 2.615 ms | 0.0411 ms | 1.00 | - |
| Json_Reflection | 4.172 ms | 0.0606 ms | 1.60 | 312 B |
| Json_SourceGen_Gzip | 9.648 ms | 0.0379 ms | 3.69 | 303016 B |
| Json_SourceGen_Brotli | 8.844 ms | 0.2683 ms | 3.38 | 302908 B |

### JavaScript decode

Median milliseconds from bytes to JavaScript values. Each result is checked against `JSON.parse` before timing. Above 1.00x means CCF is faster.

**Node 22.24.0**

| Dataset | JSON.parse | gunzip + JSON.parse | (gunzip alone) | brotli + JSON.parse | CCF plain | CCF dictionary | JSON.parse ÷ CCF dict | gzip JSON ÷ CCF dict |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| products-500 | 0.127 | 0.987 | 0.688 | 0.213 | 0.183 | 0.140 | 0.90x | 7.03x |
| products-5k | 1.743 | 6.011 | 2.969 | 2.554 | 1.543 | 0.912 | 1.91x | 6.59x |
| unique-strings-5k | 2.251 | 9.813 | 7.061 | 4.711 | 3.413 | 3.245 | 0.69x | 3.02x |
| orders-5k | 7.187 | 15.761 | 9.038 | 11.521 | 11.048 | 5.894 | 1.22x | 2.67x |

**Chromium 159**

| Dataset | JSON.parse | gunzip + JSON.parse | (gunzip alone) | brotli + JSON.parse | CCF plain | CCF dictionary | JSON.parse ÷ CCF dict | gzip JSON ÷ CCF dict |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| products-500 | 0.115 | 0.856 | 0.654 | n/a | 0.263 | 0.150 | 0.77x | 5.72x |
| products-5k | 0.987 | 4.071 | 2.350 | n/a | 2.538 | 1.052 | 0.94x | 3.87x |
| unique-strings-5k | 1.410 | 5.960 | 4.543 | n/a | 6.150 | 7.250 | 0.19x | 0.82x |
| orders-5k | 5.567 | 12.000 | 4.950 | n/a | 13.700 | 4.067 | 1.37x | 2.95x |

For a browser, compare with `JSON.parse`: the browser decompresses HTTP responses itself before the page sees them, so the gzip column does not apply there. In Node and .NET, decompression runs in your process and the gzip column does apply.
