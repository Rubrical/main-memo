using System.Globalization;

namespace MainMemo.Core.Jobs;

public static class DateDescriber
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>Data por extenso, para o usuário perceber se o agente entendeu errado (JB-08).</summary>
    public static string Describe(DateTimeOffset instant, string zoneId)
    {
        var local = TimeZoneInfo.ConvertTime(instant, Recurrence.Zone(zoneId));
        var text = local.ToString("dddd, d 'de' MMMM 'de' yyyy 'às' HH:mm", Portuguese);

        return $"{text} ({zoneId})";
    }
}
