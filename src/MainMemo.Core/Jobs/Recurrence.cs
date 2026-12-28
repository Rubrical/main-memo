namespace MainMemo.Core.Jobs;

/// <summary>JB-07: calculada em horário local a partir da âncora, só depois convertida para UTC.</summary>
public static class Recurrence
{
    public static readonly string[] All = ["none", "daily", "weekly", "monthly", "yearly"];

    public static TimeZoneInfo Zone(string id) => TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone
        : throw DomainException.Validation($"Fuso desconhecido: {id}. Use um nome como America/Sao_Paulo.");

    public static DateTimeOffset ToUtc(DateTime local, TimeZoneInfo zone)
    {
        if (zone.IsInvalidTime(local)) local = local.AddHours(1); // salto do horário de verão
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
    }

    // Sempre a partir da âncora: o dia 31 cai no último dia dos meses curtos e volta ao 31.
    private static DateTime At(DateTime anchor, string recurrence, int n) => recurrence switch
    {
        "daily" => anchor.AddDays(n),
        "weekly" => anchor.AddDays(7 * n),
        "monthly" => anchor.AddMonths(n),
        "yearly" => anchor.AddYears(n),
        _ => anchor,
    };

    /// <summary>Ocorrência mais recente até <paramref name="now"/> (ou a âncora).</summary>
    public static DateTimeOffset Latest(DateTime anchor, TimeZoneInfo zone, string recurrence, DateTimeOffset now)
    {
        var n = 0;
        while (recurrence != "none" && ToUtc(At(anchor, recurrence, n + 1), zone) <= now) n++;
        return ToUtc(At(anchor, recurrence, n), zone);
    }

    /// <summary>Primeira ocorrência depois de <paramref name="now"/>; nula se não repete (JB-06).</summary>
    public static DateTimeOffset? Next(DateTime anchor, TimeZoneInfo zone, string recurrence, DateTimeOffset now)
    {
        if (recurrence == "none") return null;
        var n = 1;
        while (ToUtc(At(anchor, recurrence, n), zone) <= now) n++;
        return ToUtc(At(anchor, recurrence, n), zone);
    }
}
