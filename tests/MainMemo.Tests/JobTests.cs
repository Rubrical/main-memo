using MainMemo.Core.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MainMemo.Tests;

public class JobTests(App app) : IClassFixture<App>
{
    private static readonly TimeZoneInfo SaoPaulo = Recurrence.Zone("America/Sao_Paulo");

    /// <summary>Data local daqui a <paramref name="ahead"/>, no formato da ferramenta.</summary>
    private string Local(TimeSpan ahead) =>
        TimeZoneInfo
            .ConvertTime(app.Time.GetUtcNow() + ahead, SaoPaulo)
            .ToString("yyyy-MM-dd'T'HH:mm");

    private int Sent(string title) => app.Mail.Sent.Count(m => m.Subject.Contains(title));

    private async Task Advance(TimeSpan time)
    {
        app.Time.Advance(time);
        await app.SendDue();
    }

    [Fact(
        DisplayName = "JB-01, JB-02 e JB-08: chega no minuto marcado, sem consultar o banco antes"
    )]
    public async Task SendsOnTime()
    {
        await using var mcp = await app.Connect();
        var created = await mcp.Call(
            "reminder_create",
            new { title = "estudar", local_datetime = Local(TimeSpan.FromMinutes(30)) }
        );
        var before = app.Commands.Count;

        await Advance(TimeSpan.FromMinutes(29));
        Assert.Equal(0, Sent("estudar"));
        Assert.Equal(before, app.Commands.Count);
        await Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(1, Sent("estudar"));
        Assert.DoesNotContain("atrasado", app.Mail.Sent[^1].Subject);
        Assert.Contains("America/Sao_Paulo", created.GetProperty("due_text").GetString());
        var past = await mcp.Try(
            "reminder_create",
            new { title = "ontem", local_datetime = Local(TimeSpan.FromDays(-1)) }
        );
        Assert.Equal("validation", past.Code);
        var yesterday = TimeZoneInfo.ConvertTime(app.Time.GetUtcNow().AddDays(-1), SaoPaulo);
        Assert.Contains(
            yesterday.ToString(
                "dddd, d 'de' MMMM",
                System.Globalization.CultureInfo.GetCultureInfo("pt-BR")
            ),
            past.Body.GetProperty("message").GetString()
        );
    }

    [Fact(
        DisplayName = "JB-01 e JB-02: o agendador em segundo plano acorda para um lembrete criado depois"
    )]
    public async Task BackgroundScheduler()
    {
        using var scheduler = ActivatorUtilities.CreateInstance<Scheduler>(app.Services);
        await scheduler.StartAsync(default);
        await using var mcp = await app.Connect();
        await mcp.Call(
            "reminder_create",
            new { title = "segundo plano", local_datetime = Local(TimeSpan.FromMinutes(5)) }
        );

        for (var i = 0; i < 100 && Sent("segundo plano") == 0; i++)
        {
            app.Time.Advance(TimeSpan.FromMinutes(1));
            await Task.Delay(100);
        }
        await scheduler.StopAsync(default);

        Assert.Equal(1, Sent("segundo plano"));
    }

    [Fact(DisplayName = "Cancelamento durante o envio não é desfeito")]
    public async Task CancelWhileSending()
    {
        await using var mcp = await app.Connect();
        var id = (
            await mcp.Call(
                "reminder_create",
                new
                {
                    title = "no meio",
                    local_datetime = Local(TimeSpan.FromMinutes(1)),
                    recurrence = "daily",
                }
            )
        )
            .GetProperty("id")
            .GetInt64();
        app.Mail.OnSend = () => mcp.Call("job_cancel", new { id, expected_version = 1 });

        await Advance(TimeSpan.FromMinutes(2));
        app.Mail.OnSend = null;

        Assert.Equal(
            "cancelled",
            (await app.Db(db => db.Jobs.AsNoTracking().FirstAsync(j => j.Id == id))).Status
        );
    }

    [Fact(DisplayName = "JB-03: lembrete cancelado dentro da janela não é enviado")]
    public async Task CancelledIsNotSent()
    {
        await using var mcp = await app.Connect();
        var id = (
            await mcp.Call(
                "reminder_create",
                new { title = "cancelado", local_datetime = Local(TimeSpan.FromMinutes(10)) }
            )
        )
            .GetProperty("id")
            .GetInt64();
        await app.Routine(); // já está na lista em memória
        await mcp.Call("job_cancel", new { id, expected_version = 1 });

        await Advance(TimeSpan.FromMinutes(11));

        Assert.Equal(0, Sent("cancelado"));
    }

    [Fact(DisplayName = "JB-06: reinício não perde; atrasado chega identificado, uma vez só")]
    public async Task LateAfterRestart()
    {
        await using var mcp = await app.Connect();
        await mcp.Call(
            "reminder_create",
            new
            {
                title = "diario",
                local_datetime = Local(TimeSpan.FromHours(2)),
                recurrence = "daily",
            }
        );
        app.Time.Advance(TimeSpan.FromDays(3)); // servidor fora do ar: várias ocorrências perdidas
        await app.Routine();
        await app.SendDue();
        await app.SendDue();

        Assert.Equal(1, Sent("diario"));
        Assert.Contains("(atrasado)", app.Mail.Sent[^1].Subject);
        var job = await app.Db(db => db.Jobs.AsNoTracking().FirstAsync(j => j.Title == "diario"));
        Assert.Equal("scheduled", job.Status);
        Assert.True(job.DueAt > app.Time.GetUtcNow());
    }

    [Fact(DisplayName = "JB-04: falha tenta em 1, 5 e 15 minutos e depois marca failed")]
    public async Task Retries()
    {
        await using var mcp = await app.Connect();
        await mcp.Call(
            "reminder_create",
            new { title = "teimoso", local_datetime = Local(TimeSpan.FromMinutes(5)) }
        );
        app.Mail.Failures = 4;

        foreach (var minutes in new[] { 6, 1, 5, 15 })
            await Advance(TimeSpan.FromMinutes(minutes));

        var job = await app.Db(db => db.Jobs.AsNoTracking().FirstAsync(j => j.Title == "teimoso"));
        Assert.Equal(("failed", 4), (job.Status, job.Attempts));
        Assert.Contains("SMTP", job.LastError);
        app.Mail.Failures = 0;
    }

    [Fact(DisplayName = "Preso em sending há mais de 10 minutos volta para scheduled")]
    public async Task StuckSendingIsRecovered()
    {
        await using var mcp = await app.Connect();
        var id = (
            await mcp.Call(
                "reminder_create",
                new { title = "preso", local_datetime = Local(TimeSpan.FromMinutes(1)) }
            )
        )
            .GetProperty("id")
            .GetInt64();
        var now = app.Time.GetUtcNow();
        await app.Db(db =>
            db.Database.ExecuteSqlAsync(
                $"update job set status = 'sending', sending_since = {now} where id = {id}"
            )
        );
        await Advance(TimeSpan.FromMinutes(12));
        await app.Routine();
        await app.SendDue();

        Assert.Equal(1, Sent("preso"));
    }

    [Fact(DisplayName = "Fase 4: pendência criada em um agente é concluída em outro")]
    public async Task TaskAcrossAgents()
    {
        await using var gemini = await app.Connect(name: "gemini");
        await using var claude = await app.Connect();
        var id = (
            await gemini.Call("task_create", new { title = "resumir os e-mails da faculdade" })
        )
            .GetProperty("id")
            .GetInt64();

        var open = await claude.Call("job_list", new { kind = "task", status = "open" });
        Assert.Contains(open.EnumerateArray(), j => j.GetProperty("id").GetInt64() == id);
        var done = await claude.Call(
            "task_complete",
            new
            {
                id,
                expected_version = 1,
                result = "feito",
            }
        );

        Assert.Equal("done", done.GetProperty("status").GetString());
        Assert.Equal(
            "version_conflict",
            (await gemini.Try("task_complete", new { id, expected_version = 1 })).Code
        );
    }

    [Fact(DisplayName = "RN-37: jobs são pessoais e exigem a permissão jobs")]
    public async Task JobsArePersonal()
    {
        await using var mine = await app.Connect();
        var other = await app.NewUser("colega@example.com");
        await using var theirs = await app.Connect((await app.NewToken(other)).Token);
        await using var limited = await app.Connect(
            (await app.NewToken(permissions: ["memory:read"])).Token
        );
        var id = (await mine.Call("task_create", new { title = "só minha" }))
            .GetProperty("id")
            .GetInt64();

        Assert.DoesNotContain((await theirs.Call("job_list")).EnumerateArray(), j =>
            j.GetProperty("id").GetInt64() == id
        );
        Assert.Equal(
            "not_found",
            (await theirs.Try("job_cancel", new { id, expected_version = 1 })).Code
        );
        Assert.Equal("forbidden", (await limited.Try("job_list")).Code);
    }
}
