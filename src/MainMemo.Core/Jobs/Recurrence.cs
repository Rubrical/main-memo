namespace MainMemo.Core.Jobs;

/// <summary>JB-07: calculada em horário local a partir da âncora, e só então convertida para UTC.</summary>
public static class Recurrence
{
    public const string None = "none";

    public static readonly string[] All = [None, "daily", "weekly", "monthly", "yearly"];

    public static TimeZoneInfo Zone(string id)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)) return zone;

        throw DomainException.Validation($"Fuso desconhecido: {id}. Use um nome como America/Sao_Paulo.");
    }

    public static DateTimeOffset ToUtc(DateTime local, TimeZoneInfo zone)
    {
        if (zone.IsInvalidTime(local))
        {
            local = local.AddHours(1); // o horário "pulado" na entrada do horário de verão
        }

        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
    }

    /// <summary>A ocorrência mais recente até <paramref name="now"/>, ou a própria âncora.</summary>
    public static DateTimeOffset Latest(DateTime anchor, TimeZoneInfo zone, string recurrence, DateTimeOffset now)
    {
        var index = 0;
        while (recurrence != None && ToUtc(Occurrence(anchor, recurrence, index + 1), zone) <= now)
        {
            index++;
        }

        return ToUtc(Occurrence(anchor, recurrence, index), zone);
    }

    /// <summary>A primeira ocorrência depois de <paramref name="now"/>; nula se não repete (JB-06).</summary>
    public static DateTimeOffset? Next(DateTime anchor, TimeZoneInfo zone, string recurrence, DateTimeOffset now)
    {
        if (recurrence == None) return null;

        var index = 1;
        while (ToUtc(Occurrence(anchor, recurrence, index), zone) <= now)
        {
            index++;
        }

        return ToUtc(Occurrence(anchor, recurrence, index), zone);
    }

    // Sempre a partir da âncora: o dia 31 cai no último dia dos meses curtos e depois volta ao 31.
    private static DateTime Occurrence(DateTime anchor, string recurrence, int index) => recurrence switch
    {
        "daily" => anchor.AddDays(index),
        "weekly" => anchor.AddDays(7 * index),
        "monthly" => anchor.AddMonths(index),
        "yearly" => anchor.AddYears(index),
        _ => anchor,
    };
}
