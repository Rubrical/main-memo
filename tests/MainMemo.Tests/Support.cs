using System.Data.Common;
using System.Net.Http.Headers;
using System.Text.Json;
using MainMemo.Api.Auth;
using MainMemo.Core;
using MainMemo.Core.Auth;
using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using MainMemo.Core.Email;
using MainMemo.Core.Jobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.Tokens;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Npgsql;
using System.Security.Cryptography;

namespace MainMemo.Tests;

public class FakeEmail : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];
    public int Failures { get; set; }

    public Func<Task>? OnSend { get; set; }

    public async Task Send(EmailMessage message, CancellationToken cancellation = default)
    {
        if (Failures-- > 0) throw new InvalidOperationException("SMTP fora do ar");
        if (OnSend is not null) await OnSend();
        Sent.Add(message);
    }
}

public class FakeAccessKeys : IAccessKeys
{
    public RsaSecurityKey Key { get; } = new(RSA.Create(2048)) { KeyId = "teste" };
    public Task<IReadOnlyCollection<SecurityKey>> Get(bool refresh) => Task.FromResult<IReadOnlyCollection<SecurityKey>>([Key]);
}

public class CommandCounter : DbCommandInterceptor
{
    public int Count;
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result, CancellationToken cancellation = default)
    {
        Interlocked.Increment(ref Count);
        return ValueTask.FromResult(result);
    }
}

public class LogCapture : ILoggerProvider, ILogger
{
    private readonly List<string> lines = [];
    public string Text { get { lock (lines) return string.Join('\n', lines); } }
    public ILogger CreateLogger(string category) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel level) => true;
    public void Log<TState>(LogLevel level, EventId id, TState state, Exception? e, Func<TState, Exception?, string> format)
    {
        lock (lines) lines.Add($"{format(state, e)} {e}");
    }
    public void Dispose() { }
}

/// <summary>API em memória com um banco próprio no Postgres local, apagado no fim.</summary>
public class App : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Email = "filipe@example.com", AccessDomain = "time.cloudflareaccess.com", Audience = "aud-teste";
    private static readonly string PostgresServer = Environment.GetEnvironmentVariable("TEST_DATABASE_URL") ?? "Host=localhost;Port=54329;Username=postgres";
    private readonly string database = $"mm_test_{Guid.NewGuid():N}";

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2027, 1, 5, 12, 0, 0, TimeSpan.Zero));
    public FakeEmail Mail { get; } = new();
    public FakeAccessKeys AccessKeys { get; } = new();
    public CommandCounter Commands { get; } = new();
    public LogCapture Logs { get; } = new();
    public string Environment_ { get; init; } = "Production";
    public string ConnectionString => new NpgsqlConnectionStringBuilder(ConnectionStrings.Parse(PostgresServer)) { Database = database }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environment_);
        builder.UseSetting("DATABASE_URL", ConnectionString);
        builder.UseSetting("BOOTSTRAP_EMAIL", Email);
        builder.UseSetting("SCHEDULER_ENABLED", "false");
        builder.UseSetting("ACCESS_TEAM_DOMAIN", AccessDomain);
        builder.UseSetting("ACCESS_AUD", Audience);
        builder.UseSetting("PANEL_HOST", "localhost");
        builder.UseSetting("EMAIL_HOST", "");
        builder.ConfigureLogging(logging => logging.ClearProviders().AddProvider(Logs));
        builder.ConfigureServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Time));
            services.Replace(ServiceDescriptor.Singleton<IEmailSender>(Mail));
            services.Replace(ServiceDescriptor.Singleton<IAccessKeys>(AccessKeys));
            services.ConfigureDbContext<MemoDb>(o => o.AddInterceptors(Commands));
        });
    }

    public ValueTask InitializeAsync()
    {
        _ = Services; // sobe a API, migra e cria o usuário
        return ValueTask.CompletedTask;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(ConnectionStrings.Parse(PostgresServer)) { Database = "postgres" }.ConnectionString);
        await admin.OpenAsync();
        await using var drop = new NpgsqlCommand($"drop database if exists {database} with (force)", admin);
        await drop.ExecuteNonQueryAsync();
    }

    public async Task<T> Scoped<TService, T>(Func<TService, Task<T>> work) where TService : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task<T> Db<T>(Func<MemoDb, Task<T>> work) => Scoped(work);
    public Task Routine() => Scoped<HourlyRoutine, bool>(async r => { await r.Run(); return true; });
    public Task SendDue() => Scoped<ReminderSender, bool>(async s => { await s.SendDue(); return true; });
    public Task<long> NewUser(string email) => Db(db => db.EnsureUser(email, Time));
    public Task<long> Owner() => NewUser(Email);

    public async Task<NewToken> NewToken(long? userId = null, string transport = "header", string[]? permissions = null)
    {
        var owner = userId ?? await Owner();
        return await Scoped<ClientService, NewToken>(s => s.Create(owner, $"teste-{Guid.NewGuid():N}"[..20], transport, permissions));
    }

    public HttpClient Http(string? token = null, string userAgent = "claude-code/1.0")
    {
        var http = CreateClient();
        if (token is not null) http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        return http;
    }

    /// <summary>Cliente MCP oficial. Token de URL vai no caminho.</summary>
    public async Task<Mcp> Connect(string? token = null, string transport = "header", string name = "claude-code", string userAgent = "claude-code/1.0")
    {
        token ??= (await NewToken()).Token;
        var http = Http(transport == "header" ? token : null, userAgent);
        var options = new HttpClientTransportOptions { Endpoint = new Uri(http.BaseAddress!, transport == "header" ? "/mcp" : $"/mcp/{token}"), TransportMode = HttpTransportMode.StreamableHttp };
        var client = await McpClient.CreateAsync(new HttpClientTransport(options, http, ownsHttpClient: true),
            new McpClientOptions { ClientInfo = new Implementation { Name = name, Version = "1.0" } });
        return new Mcp(client);
    }
}

public record ToolResult(bool IsError, JsonElement Body)
{
    public string Code => Body.GetProperty("code").GetString()!;
    public long Id => Body.GetProperty("id").GetInt64();
}

public class Mcp(McpClient client) : IAsyncDisposable
{
    public McpClient Client => client;

    /// <summary>Chama a ferramenta e devolve o JSON; erro inclusive.</summary>
    public async Task<ToolResult> Try(string tool, object? args = null)
    {
        var arguments = args?.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(args));
        var result = await client.CallToolAsync(tool, arguments);
        var text = result.Content.OfType<TextContentBlock>().First().Text;
        return new(result.IsError == true, text.StartsWith('{') || text.StartsWith('[') ? JsonDocument.Parse(text).RootElement : JsonSerializer.SerializeToElement(text));
    }

    public async Task<JsonElement> Call(string tool, object? args = null)
    {
        var result = await Try(tool, args);
        Assert.False(result.IsError, $"{tool}: {result.Body}");
        return result.Body;
    }

    public async Task<long> Subtopic(string subtopic, string topic = "Main Memo", string area = "Projetos") =>
        (await Call("subtopic_ensure", new { area, topic, subtopic })).GetProperty("subtopic_id").GetInt64();

    public async Task<long> Write(long subtopic, string content) => (await Call("memory_write", new { subtopic_id = subtopic, content })).GetProperty("id").GetInt64();

    public ValueTask DisposeAsync() => client.DisposeAsync();
}
