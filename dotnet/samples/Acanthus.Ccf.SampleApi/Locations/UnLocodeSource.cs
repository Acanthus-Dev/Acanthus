using System.Globalization;
using System.Text;

namespace Acanthus.Ccf.SampleApi.Locations;

/// <summary>
/// Downloads and parses UN/LOCODE (maintained by UNECE, https://unlocode.unece.org) in the cleaned UTF-8 CSV layout of
/// https://github.com/datasets/un-locode. The data is downloaded at seed time and never committed: its licence does not
/// clearly allow redistribution.
/// </summary>
public static class UnLocodeSource
{
    /// <summary>Downloads the code list and its lookup tables and turns them into rows, in the file's order (by LOCODE).</summary>
    public static async Task<List<Location>> LoadAsync(HttpClient http, string baseUrl, CancellationToken cancellationToken)
    {
        var root = baseUrl.TrimEnd('/') + "/";
        var codes = await http.GetStringAsync(root + "code-list.csv", cancellationToken);
        var countries = await http.GetStringAsync(root + "country-codes.csv", cancellationToken);
        var subdivisions = await http.GetStringAsync(root + "subdivision-codes.csv", cancellationToken);
        return Build(codes, countries, subdivisions);
    }

    /// <summary>Joins the three CSV files. Entries marked <c>X</c> (to be removed) are skipped.</summary>
    public static List<Location> Build(string codeListCsv, string countryCsv, string subdivisionCsv)
    {
        var countryNames = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var r in Rows(countryCsv, "CountryCode", "CountryName"))
        {
            countryNames[r[0]] = r[1];
        }

        var subdivisions = new Dictionary<(string, string), (string Name, string Type)>();
        foreach (var r in Rows(subdivisionCsv, "SUCountry", "SUCode", "SUName", "SUType"))
        {
            subdivisions.TryAdd((r[0], r[1]), (r[2], r[3]));
        }

        var list = new List<Location>(120_000);
        foreach (var r in Rows(codeListCsv, "Change", "Country", "Location", "Name", "NameWoDiacritics", "Subdivision", "Status", "Function", "Date", "IATA", "Coordinates", "Remarks"))
        {
            if (r[0] == "X")
            {
                continue;
            }

            var country = r[1];
            var subdivision = NullIfEmpty(r[5]);
            var function = r[7].PadRight(8, '-');
            (string Name, string Type) s = ("", "");
            var found = subdivision is not null && subdivisions.TryGetValue((country, subdivision), out s);
            var (lat, lon) = ParseCoordinates(r[10]);
            list.Add(new Location
            {
                Locode = country + r[2],
                CountryCode = country,
                CountryName = countryNames.GetValueOrDefault(country, country),
                Name = r[3],
                NameAscii = r[4],
                SubdivisionCode = subdivision,
                SubdivisionName = found ? s.Name : null,
                SubdivisionType = found ? NullIfEmpty(s.Type) : null,
                Status = NullIfEmpty(r[6]),
                FunctionCode = function,
                IsPort = Has(function, 0),
                IsRailTerminal = Has(function, 1),
                IsRoadTerminal = Has(function, 2),
                IsAirport = Has(function, 3),
                IsPostalExchange = Has(function, 4),
                IsMultimodal = Has(function, 5),
                IsFixedTransport = Has(function, 6),
                IsBorderCrossing = Has(function, 7),
                Iata = NullIfEmpty(r[9]),
                Latitude = lat,
                Longitude = lon,
                Remarks = NullIfEmpty(r[11]),
                LastUpdated = ParseYearMonth(r[8]),
            });
        }

        return list;
    }

    /// <summary>A position holds its own digit (or <c>B</c>) when the function applies; <c>-</c> or <c>0</c> (unknown) otherwise.</summary>
    private static bool Has(string function, int position) => function[position] is not '-' and not '0';

    /// <summary><c>4230N 00131E</c> is 42°30′N 1°31′E.</summary>
    internal static (decimal? Latitude, decimal? Longitude) ParseCoordinates(string value)
    {
        if (value.Length != 12 || value[5] != ' ' ||
            !int.TryParse(value.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var latDeg) ||
            !int.TryParse(value.AsSpan(2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var latMin) ||
            !int.TryParse(value.AsSpan(6, 3), NumberStyles.None, CultureInfo.InvariantCulture, out var lonDeg) ||
            !int.TryParse(value.AsSpan(9, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var lonMin) ||
            value[4] is not ('N' or 'S') || value[11] is not ('E' or 'W'))
        {
            return (null, null);
        }

        var lat = Math.Round(latDeg + latMin / 60m, 5, MidpointRounding.AwayFromZero);
        var lon = Math.Round(lonDeg + lonMin / 60m, 5, MidpointRounding.AwayFromZero);
        return (value[4] == 'S' ? -lat : lat, value[11] == 'W' ? -lon : lon);
    }

    /// <summary><c>YYMM</c>; UN/LOCODE dates run from 1980, so 80–99 are 19xx and the rest 20xx.</summary>
    internal static DateTime? ParseYearMonth(string value)
    {
        if (value.Length != 4 ||
            !int.TryParse(value.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var yy) ||
            !int.TryParse(value.AsSpan(2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var mm) ||
            mm is < 1 or > 12)
        {
            return null;
        }

        return new DateTime(yy >= 80 ? 1900 + yy : 2000 + yy, mm, 1, 0, 0, 0, DateTimeKind.Utc);
    }

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    /// <summary>Data rows of an RFC 4180 CSV file, after checking that the header starts with the expected columns.</summary>
    private static IEnumerable<string[]> Rows(string csv, params string[] columns)
    {
        using var records = Parse(csv).GetEnumerator();
        if (!records.MoveNext() || records.Current.Length < columns.Length || !columns.AsSpan().SequenceEqual(records.Current.AsSpan(0, columns.Length)))
        {
            throw new InvalidDataException($"Unexpected UN/LOCODE CSV header; expected {string.Join(',', columns)}.");
        }

        while (records.MoveNext())
        {
            var r = records.Current;
            if (r.Length == 1 && r[0].Length == 0)
            {
                continue; // blank line
            }

            if (r.Length < columns.Length)
            {
                throw new InvalidDataException($"A UN/LOCODE CSV row has {r.Length} fields, expected {columns.Length}.");
            }

            yield return r;
        }
    }

    private static IEnumerable<string[]> Parse(string csv)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var i = 0;
        if (csv.Length > 0 && csv[0] == '﻿')
        {
            i = 1;
        }

        while (i < csv.Length)
        {
            var c = csv[i];
            if (c == '"' && field.Length == 0)
            {
                i++;
                while (i < csv.Length)
                {
                    if (csv[i] == '"')
                    {
                        if (i + 1 < csv.Length && csv[i + 1] == '"')
                        {
                            field.Append('"');
                            i += 2;
                            continue;
                        }

                        i++;
                        break;
                    }

                    field.Append(csv[i++]);
                }

                continue;
            }

            if (c == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n' || c == '\r')
            {
                fields.Add(field.ToString());
                field.Clear();
                yield return fields.ToArray();
                fields.Clear();
                if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n')
                {
                    i++;
                }
            }
            else
            {
                field.Append(c);
            }

            i++;
        }

        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            yield return fields.ToArray();
        }
    }
}
