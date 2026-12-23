namespace Acanthus.Ccf.Benchmarks.Matrix;

/// <summary>
/// Maps rows to and from the generated Protobuf messages. Used to prepare the data and to check round trips; it is
/// never inside a timed region, so an application that keeps its own DTOs pays this cost on top.
/// </summary>
internal static class ProtoMap
{
    private static long Cents(decimal value) => (long)(value * 100m);

    private static decimal FromCents(long value) => value / 100m;

    private static long Ms(DateTime value) => new DateTimeOffset(value).ToUnixTimeMilliseconds();

    private static DateTime FromMs(long value) => DateTimeOffset.FromUnixTimeMilliseconds(value).UtcDateTime;

    public static Proto.RepetitiveList ToProto(List<RepetitiveRow> rows)
    {
        var list = new Proto.RepetitiveList();
        list.Rows.AddRange(rows.Select(r => new Proto.RepetitiveRow
        {
            Id = r.Id, Category = r.Category, Brand = r.Brand, Country = r.Country, Status = r.Status, PriceCents = Cents(r.Price), Quantity = r.Quantity,
        }));
        return list;
    }

    public static List<RepetitiveRow> FromProto(Proto.RepetitiveList list) => list.Rows.Select(r => new RepetitiveRow
    {
        Id = r.Id, Category = r.Category, Brand = r.Brand, Country = r.Country, Status = r.Status, Price = FromCents(r.PriceCents), Quantity = r.Quantity,
    }).ToList();

    public static Proto.UniqueList ToProto(List<UniqueRow> rows)
    {
        var list = new Proto.UniqueList();
        list.Rows.AddRange(rows.Select(r => new Proto.UniqueRow { Id = r.Id, Name = r.Name, Email = r.Email, Reference = r.Reference, Note = r.Note }));
        return list;
    }

    public static List<UniqueRow> FromProto(Proto.UniqueList list) =>
        list.Rows.Select(r => new UniqueRow { Id = r.Id, Name = r.Name, Email = r.Email, Reference = r.Reference, Note = r.Note }).ToList();

    public static Proto.NumericList ToProto(List<NumericRow> rows)
    {
        var list = new Proto.NumericList();
        list.Rows.AddRange(rows.Select(r => new Proto.NumericRow
        {
            Id = r.Id, AtMs = Ms(r.At), Count = r.Count, Stock = r.Stock, AmountCents = Cents(r.Amount),
            Temperature = r.Temperature, Pressure = r.Pressure, Active = r.Active,
        }));
        return list;
    }

    public static List<NumericRow> FromProto(Proto.NumericList list) => list.Rows.Select(r => new NumericRow
    {
        Id = r.Id, At = FromMs(r.AtMs), Count = r.Count, Stock = r.Stock, Amount = FromCents(r.AmountCents),
        Temperature = r.Temperature, Pressure = r.Pressure, Active = r.Active,
    }).ToList();

    public static Proto.NullsList ToProto(List<NullsRow> rows)
    {
        var list = new Proto.NullsList();
        foreach (var r in rows)
        {
            // Absent optional fields are simply never set.
            var m = new Proto.NullsRow { Id = r.Id };
            if (r.Nickname is not null) m.Nickname = r.Nickname;
            if (r.City is not null) m.City = r.City;
            if (r.Score is { } score) m.Score = score;
            if (r.Discount is { } discount) m.DiscountCents = Cents(discount);
            if (r.LastSeen is { } seen) m.LastSeenMs = Ms(seen);
            if (r.Verified is { } verified) m.Verified = verified;
            if (r.Rating is { } rating) m.Rating = rating;
            list.Rows.Add(m);
        }

        return list;
    }

    public static List<NullsRow> FromProto(Proto.NullsList list) => list.Rows.Select(r => new NullsRow
    {
        Id = r.Id,
        Nickname = r.HasNickname ? r.Nickname : null,
        City = r.HasCity ? r.City : null,
        Score = r.HasScore ? r.Score : null,
        Discount = r.HasDiscountCents ? FromCents(r.DiscountCents) : null,
        LastSeen = r.HasLastSeenMs ? FromMs(r.LastSeenMs) : null,
        Verified = r.HasVerified ? r.Verified : null,
        Rating = r.HasRating ? r.Rating : null,
    }).ToList();
}
