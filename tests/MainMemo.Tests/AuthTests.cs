using System.Net;
using System.Net.Http.Json;
using MainMemo.Core;
using MainMemo.Core.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MainMemo.Tests;

public class AuthTests(App app) : IClassFixture<App>
{
    private static readonly object Ping = new
    {
        jsonrpc = "2.0",
        id = 1,
        method = "ping",
    };

    /// <summary>Requisição crua ao MCP, para olhar o status HTTP.</summary>
    private async Task<HttpStatusCode> Post(
        string path,
        string? bearer = null,
        string userAgent = "claude-code/1.0",
        object? body = null
    )
    {
        using var http = app.Http(bearer, userAgent);
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body ?? Ping),
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        return (await http.SendAsync(request)).StatusCode;
    }

    private static object Initialize(string name, string version = "1.0") =>
        new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2025-06-18",
                capabilities = new { },
                clientInfo = new { name, version },
            },
        };

    [Fact(DisplayName = "TK-06: token inválido é recusado sem consultar o banco")]
    public async Task UnknownTokenDoesNotTouchDatabase()
    {
        var before = app.Commands.Count;

        Assert.Equal(HttpStatusCode.Unauthorized, await Post("/mcp", "mm_inexistente"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Post("/mcp"));
        Assert.Equal(HttpStatusCode.NotFound, await Post("/mcp/mm_inexistente"));
        Assert.Equal(before, app.Commands.Count);
    }

    [Fact(DisplayName = "TK-04 e TK-05: cada token no seu lugar, e URL nunca exclui")]
    public async Task HeaderAndUrlTokens()
    {
        var header = (await app.NewToken()).Token;
        var url = (await app.NewToken(transport: "url")).Token;

        Assert.Equal(HttpStatusCode.NotFound, await Post($"/mcp/{header}"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Post("/mcp", url));
        Assert.Equal(HttpStatusCode.OK, await Post($"/mcp/{url}"));
        var owner = await app.Owner();
        await Assert.ThrowsAsync<DomainException>(() =>
            app.NewToken(owner, "url", [Permissions.Read, Permissions.Delete])
        );
        await Assert.ThrowsAnyAsync<Exception>(() =>
            app.Db(db =>
                db.Database.ExecuteSqlAsync(
                    $"update api_client set permissions = array['memory:delete'] where transport = 'url'"
                )
            )
        );

        await using var web = await app.Connect(url, "url", "gemini");
        var id = await web.Write(await web.Subtopic("Web"), "gravado pelo cliente web");
        Assert.Equal(
            "forbidden",
            (await web.Try("memory_delete", new { id, expected_version = 1 })).Code
        );
    }

    [Fact(DisplayName = "TK-03: o banco guarda só o hash")]
    public async Task OnlyHashIsStored()
    {
        var created = await app.NewToken();
        var stored = await app.Db(db =>
            db.Clients.AsNoTracking().FirstAsync(c => c.Id == created.Client.Id)
        );

        Assert.StartsWith("mm_", created.Token);
        Assert.Equal(ApiToken.Hash(created.Token), stored.TokenHash);
        Assert.Equal(created.Token[..8], stored.TokenPrefix);
    }

    [Fact(DisplayName = "TK-09 a TK-13: outro nome bloqueia e avisa uma vez; outra versão não")]
    public async Task NameMismatchBlocks()
    {
        var created = await app.NewToken();
        Assert.Equal(
            HttpStatusCode.OK,
            await Post("/mcp", created.Token, body: Initialize("claude-code"))
        );
        app.Time.Advance(TimeSpan.FromMinutes(11));
        Assert.Equal(
            HttpStatusCode.OK,
            await Post(
                "/mcp",
                created.Token,
                userAgent: "claude-code/2.0",
                body: Initialize("claude-code", "9.9")
            )
        );
        Assert.Equal(HttpStatusCode.OK, await Post("/mcp", created.Token)); // sem nome, mesma família
        var sent = app.Mail.Sent.Count;

        Assert.Equal(
            HttpStatusCode.Forbidden,
            await Post("/mcp", created.Token, body: Initialize("outro-app"))
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            await Post("/mcp", created.Token, body: Initialize("claude-code"))
        );

        Assert.Equal(sent + 1, app.Mail.Sent.Count);
        Assert.Equal(App.Email, app.Mail.Sent[^1].To);
        Assert.DoesNotContain(created.Token, app.Mail.Sent[^1].Body);
        Assert.True(
            await app.Db(db =>
                db.SecurityEvents.AnyAsync(e =>
                    e.ClientId == created.Client.Id && e.Kind == "mismatch_blocked"
                )
            )
        );

        var owner = await app.Owner();
        await app.Scoped<ClientService, ClientSummary>(s =>
            s.Unblock(Actor.Panel(owner), created.Client.Id)
        ); // TK-15
        Assert.Equal(
            HttpStatusCode.OK,
            await Post("/mcp", created.Token, body: Initialize("outro-app"))
        );
    }

    [Fact(DisplayName = "Vínculo em andamento não desfaz uma revogação")]
    public async Task BindingDoesNotReviveRevokedClient()
    {
        var created = await app.NewToken();
        var owner = await app.Owner();
        var cached = app.Services.GetRequiredService<ClientRegistry>().Find(created.Token)!; // como uma requisição já autenticada
        await app.Scoped<ClientService, ClientSummary>(s =>
            s.Revoke(Actor.Panel(owner), created.Client.Id)
        );

        await app.Scoped<ClientBinding, bool>(s => s.Verify(cached, "claude-code", "claude-code"));

        Assert.Null(app.Services.GetRequiredService<ClientRegistry>().Find(created.Token));
        Assert.Equal(
            "revoked",
            (
                await app.Db(db =>
                    db.Clients.AsNoTracking().FirstAsync(c => c.Id == created.Client.Id)
                )
            ).Status
        );
    }

    [Fact(
        DisplayName = "TK-10 e TK-11: na janela aprende famílias; depois, sem nome, compara o User-Agent"
    )]
    public async Task UserAgentFamilies()
    {
        var token = (await app.NewToken()).Token;
        Assert.Equal(HttpStatusCode.OK, await Post("/mcp", token, "node/1"));
        Assert.Equal(HttpStatusCode.OK, await Post("/mcp", token, "undici/1"));
        app.Time.Advance(TimeSpan.FromMinutes(11));

        Assert.Equal(HttpStatusCode.OK, await Post("/mcp", token, "undici/2"));
        Assert.Equal(HttpStatusCode.Forbidden, await Post("/mcp", token, "curl/8"));
    }

    [Fact(DisplayName = "TK-20: nenhum log contém o token da URL")]
    public async Task TokenNeverReachesLogs()
    {
        var token = (await app.NewToken(transport: "url")).Token;

        await using (var web = await app.Connect(token, "url", "gemini"))
            await web.Call("workspace_list");
        await Post($"/mcp/{token}");
        await Post($"/mcp/{token}/extra", body: "lixo");

        Assert.DoesNotContain(token, app.Logs.Text);
        Assert.DoesNotContain(token[3..], app.Logs.Text);

        var files = ReadLogFiles();
        Assert.NotEmpty(files);
        Assert.DoesNotContain(token[3..], files);
    }

    /// <summary>Os arquivos ficam abertos pelo Serilog, por isso o FileShare.</summary>
    private string ReadLogFiles()
    {
        var contents = Directory.GetFiles(app.LogDirectory).Select(path =>
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return new StreamReader(file).ReadToEnd();
        });

        return string.Concat(contents);
    }

    [Fact(DisplayName = "TK-08: 60 requisições por minuto por token e 10 falhas por IP")]
    public async Task RateLimits()
    {
        app.Time.Advance(TimeSpan.FromMinutes(2));
        var token = (await app.NewToken()).Token;
        for (var i = 0; i < 60; i++)
            Assert.Equal(HttpStatusCode.OK, await Post("/mcp", token));
        Assert.Equal((HttpStatusCode)429, await Post("/mcp", token));

        for (var i = 0; i < 10; i++)
            await Post("/mcp", "mm_errado");
        Assert.Equal((HttpStatusCode)429, await Post("/mcp", "mm_errado"));

        app.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.OK, await Post("/mcp", token));
    }

    [Fact(DisplayName = "OP-01: /health não consulta o banco")]
    public async Task HealthWithoutDatabase()
    {
        using var http = app.CreateClient();
        var before = app.Commands.Count;

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
        Assert.Equal(before, app.Commands.Count);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health/db")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await http.GetAsync("/.well-known/oauth-authorization-server")).StatusCode
        );
    }

    [Fact(DisplayName = "Ferramentas de leitura são readOnly e memory_delete é destrutiva")]
    public async Task ToolAnnotations()
    {
        await using var mcp = await app.Connect();
        var tools = await mcp.Client.ListToolsAsync();

        Assert.Equal(17, tools.Count);
        Assert.True(
            tools.Single(t => t.Name == "memory_read").ProtocolTool.Annotations!.ReadOnlyHint
        );
        Assert.True(
            tools.Single(t => t.Name == "memory_delete").ProtocolTool.Annotations!.DestructiveHint
        );
        Assert.DoesNotContain(tools, t =>
            t.ProtocolTool.InputSchema.ToString().Contains("user_id")
        );
    }
}
