using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Acanthus.Ccf.Benchmarks.Matrix;

/// <summary>Turns the size measurements and BenchmarkDotNet's JSON results into the tables of docs/BENCHMARKS.md.</summary>
internal static class MatrixReport
{
    private static readonly int[] RowCounts = { 1, 10, 1000, 10000 };
    private static readonly Shape[] Shapes = Enum.GetValues<Shape>();
    private static readonly Format[] Formats = Enum.GetValues<Format>();

    /// <summary>Checks every format's round trip (raw, gzip, Brotli) and returns the size tables.</summary>
    public static string Sizes()
    {
        var sizes = new Dictionary<(Shape, int, Format, Codec?), int>();
        var schemas = new Dictionary<Shape, (string Id, int Raw, int Gzip, int Brotli)>();
        foreach (var shape in Shapes)
        {
            foreach (var rows in RowCounts)
            {
                var c = MatrixCase.Create(shape, rows);
                var schema = Encoding.UTF8.GetBytes(c.Schema.CanonicalJson);
                schemas[shape] = (c.Schema.IdHex, schema.Length, MatrixCase.Compress(Codec.Gzip, schema).Length, MatrixCase.Compress(Codec.Brotli, schema).Length);
                foreach (var format in Formats)
                {
                    var payload = c.Payload(format);
                    c.Verify(format, payload);
                    sizes[(shape, rows, format, null)] = payload.Length;
                    foreach (var codec in Enum.GetValues<Codec>())
                    {
                        var compressed = MatrixCase.Compress(codec, payload);
                        var back = new byte[payload.Length];
                        MatrixCase.Decompress(codec, compressed, back);
                        c.Verify(format, back);
                        sizes[(shape, rows, format, codec)] = compressed.Length;
                    }
                }
            }
        }

        var sb = new StringBuilder();
        foreach (var codec in new Codec?[] { null, Codec.Gzip, Codec.Brotli })
        {
            sb.Append($"**{(codec is null ? "Uncompressed" : codec + " (`CompressionLevel." + MatrixCase.Level + "`)")}, bytes, schema not included**\n\n");
            Table(sb, (s, r, f) => N(sizes[(s, r, f, codec)]));
        }

        sb.Append("**CCF totals with the schema fetch**\n\n");
        sb.Append("| Shape | Rows | Schema | Schema gzip | Cached: CCF dict | First: CCF dict + schema | JSON | Cached gzip | First gzip | JSON gzip |\n| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |\n");
        foreach (var s in Shapes)
        {
            foreach (var r in RowCounts)
            {
                var ccf = sizes[(s, r, Format.CcfDictionary, null)];
                var gz = sizes[(s, r, Format.CcfDictionary, Codec.Gzip)];
                var schema = schemas[s];
                sb.Append($"| {s} | {N(r)} | {N(schema.Raw)} | {N(schema.Gzip)} | {N(ccf)} | {N(ccf + schema.Raw)} | {N(sizes[(s, r, Format.Json, null)])} | {N(gz)} | {N(gz + schema.Gzip)} | {N(sizes[(s, r, Format.Json, Codec.Gzip)])} |\n");
            }
        }

        return sb.ToString();
    }

    /// <summary>Time and allocation tables from BenchmarkDotNet's <c>*-report-brief.json</c> files.</summary>
    public static string Times(string resultsDirectory)
    {
        var results = new Dictionary<(string Method, string Parameters), (double Mean, long Allocated)>();
        foreach (var file in Directory.GetFiles(resultsDirectory, "*Matrix*-report-brief.json", SearchOption.AllDirectories))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            foreach (var b in doc.RootElement.GetProperty("Benchmarks").EnumerateArray())
            {
                results[(b.GetProperty("Method").GetString()!, b.GetProperty("Parameters").GetString()!)] =
                    (b.GetProperty("Statistics").GetProperty("Mean").GetDouble(), b.GetProperty("Memory").GetProperty("BytesAllocatedPerOperation").GetInt64());
            }
        }

        (double Mean, long Allocated) Get(string method, Shape s, int r, Format f, Codec? c = null)
        {
            var wanted = new List<string> { $"Shape={s}", $"Rows={r}", $"Format={f}" };
            if (c is not null)
            {
                wanted.Add($"Codec={c}");
            }

            var hit = results.Where(e => e.Key.Method == method && wanted.ToHashSet().SetEquals(e.Key.Parameters.Split('&'))).ToList();
            return hit.Count == 1 ? hit[0].Value : throw new InvalidOperationException($"{hit.Count} results for {method} {string.Join('&', wanted)}");
        }

        var sb = new StringBuilder();
        foreach (var codec in Enum.GetValues<Codec>())
        {
            sb.Append($"**Server total: encode + {codec}, µs** (sum of the two means)\n\n");
            Table(sb, (s, r, f) => Us(Get("Encode", s, r, f).Mean + Get("Compress", s, r, f, codec).Mean));
            sb.Append($"**Client total: {codec} decompress + decode, µs** (sum of the two means)\n\n");
            Table(sb, (s, r, f) => Us(Get("Decode", s, r, f).Mean + Get("Decompress", s, r, f, codec).Mean));
        }

        foreach (var method in new[] { "Encode", "Decode" })
        {
            sb.Append($"**{method}, mean time in µs**\n\n");
            Table(sb, (s, r, f) => Us(Get(method, s, r, f).Mean));
            sb.Append($"**{method}, allocated KB**\n\n");
            Table(sb, (s, r, f) => (Get(method, s, r, f).Allocated / 1024.0).ToString("N1", CultureInfo.InvariantCulture));
        }

        foreach (var codec in Enum.GetValues<Codec>())
        {
            foreach (var method in new[] { "Compress", "Decompress" })
            {
                sb.Append($"**{codec} {method.ToLowerInvariant()} alone, mean time in µs**\n\n");
                Table(sb, (s, r, f) => Us(Get(method, s, r, f, codec).Mean));
                sb.Append($"**{codec} {method.ToLowerInvariant()} alone, allocated KB**\n\n");
                Table(sb, (s, r, f) => (Get(method, s, r, f, codec).Allocated / 1024.0).ToString("N1", CultureInfo.InvariantCulture));
            }
        }

        return sb.ToString();
    }

    private static void Table(StringBuilder sb, Func<Shape, int, Format, string> cell)
    {
        sb.Append("| Shape | Rows | CCF dictionary | CCF plain | JSON | MessagePack | Protobuf |\n| --- | ---: | ---: | ---: | ---: | ---: | ---: |\n");
        foreach (var s in Shapes)
        {
            foreach (var r in RowCounts)
            {
                sb.Append($"| {s} | {N(r)} | {string.Join(" | ", Formats.Select(f => cell(s, r, f)))} |\n");
            }
        }

        sb.Append('\n');
    }

    private static string N(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private static string Us(double nanoseconds)
    {
        var us = nanoseconds / 1000;
        return us.ToString(us < 10 ? "N2" : us < 100 ? "N1" : "N0", CultureInfo.InvariantCulture);
    }
}
