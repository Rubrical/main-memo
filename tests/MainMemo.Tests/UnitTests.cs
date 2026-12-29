using MainMemo.Core;
using MainMemo.Core.Data;
using MainMemo.Core.Jobs;
using MainMemo.Core.Knowledge;
using Npgsql;

namespace MainMemo.Tests;

public class UnitTests
{
    private static readonly TimeZoneInfo Zone = Recurrence.Zone("America/Sao_Paulo");

    [Fact(DisplayName = "JB-07: mensal do dia 31 cai no fim de fevereiro e volta ao 31")]
    public void MonthlyOnThe31st()
    {
        var anchor = new DateTime(2027, 1, 31, 8, 0, 0);
        var date = Recurrence.ToUtc(anchor, Zone);
        var days = new List<string>();
        for (var i = 0; i < 3; i++)
        {
            date = Recurrence.Next(anchor, Zone, "monthly", date)!.Value;
            days.Add(TimeZoneInfo.ConvertTime(date, Zone).ToString("MM-dd HH:mm"));
        }

        Assert.Equal(["02-28 08:00", "03-31 08:00", "04-30 08:00"], days);
        Assert.Null(Recurrence.Next(anchor, Zone, "none", date));
    }

    [Theory(DisplayName = "RN-15: recusa o que parece segredo, sem repetir o valor")]
    [InlineData("-----BEGIN RSA PRIVATE KEY-----")]
    [InlineData("use ghp_abcdefghijklmnopqrstuvwxyz012345")]
    [InlineData("AKIAIOSFODNN7EXAMPLE")]
    [InlineData("chave sk-proj-abcdefghijklmnop1234")]
    [InlineData("mm_0123456789012345678901234567890123456789012")]
    [InlineData("Senha: hunter2")]
    public void Secrets(string text)
    {
        var error = Assert.Throws<DomainException>(() => TextRules.Content(text));
        Assert.Equal("secret_detected", error.Code);
        Assert.DoesNotContain("hunter2", error.Message);
    }

    [Fact(DisplayName = "RN-09: NFC, LF e sem espaços nas pontas")]
    public void Normalization() =>
        Assert.Equal("café\nfim", TextRules.Content("  cafe\u0301\r\nfim  "));

    [Fact(DisplayName = "DATABASE_URL do Neon vira connection string com pool de 5")]
    public void DatabaseUrl()
    {
        var builder = new NpgsqlConnectionStringBuilder(
            ConnectionStrings.Parse("postgresql://user:p%40ss@ep-x.neon.tech/main?sslmode=require")
        );
        Assert.Equal(
            ("ep-x.neon.tech", "main", "p@ss", SslMode.Require, 5),
            (builder.Host, builder.Database, builder.Password, builder.SslMode, builder.MaxPoolSize)
        );
    }
}
