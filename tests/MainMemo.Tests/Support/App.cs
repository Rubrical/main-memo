using System.Net.Http.Headers;
using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using MainMemo.Core.Email;
using MainMemo.Core.Jobs;
using MainMemo.Core.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Npgsql;

namespace MainMemo.Tests;

/// <summary>API em memória com um banco próprio no Postgres local, apagado no fim.</summary>
public class App : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Email = "filipe@example.com";
    public const string Password = "senha-de-teste-123";

    private static readonly string PostgresServer = Environment.GetEnvironmentVariable(
        "TEST_DATABASE_URL"
    ) ?? "Host=localhost;Port=54329;Username=postgres";

    private readonly string database = $"mm_test_{Guid.NewGuid():N}";

    public FakeTimeProvider Time { get; } =
        new(new DateTimeOffset(2027, 1, 5, 12, 0, 0, TimeSpan.Zero));
    public FakeEmail Mail { get; } = new();
    public CommandCounter Commands { get; } = new();

    /// <summary>Alto de propósito: o relógio dos testes fica parado no mesmo minuto.</summary>
    public int AuthRequestsPerMinute { get; init; } = 1000;

    /// <summary>Um painel de mentira, para testar como o Kestrel o entrega.</summary>
    private readonly string webRoot = Directory.CreateTempSubdirectory("mm_web_").FullName;

    public string LogDirectory => Path.Combine(webRoot, "logs");

    public string ConnectionString => ConnectionTo(database);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(Path.Combine(webRoot, "assets"));
        File.WriteAllText(Path.Combine(webRoot, "index.html"), "<title>painel</title>");
        File.WriteAllText(Path.Combine(webRoot, "assets", "app.js"), "// app");

        builder.UseEnvironment("Production");
        builder.UseWebRoot(webRoot);
        builder.UseSetting("DATABASE_URL", ConnectionString);
        // Vence o appsettings.json, o que o UseSetting não faz.
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Serilog:WriteTo:File:Args:path"] = Path.Combine(LogDirectory, "teste-.log"),
        }));
        builder.UseSetting("BOOTSTRAP_EMAIL", Email);
        builder.UseSetting("PUBLIC_URL", "http://localhost");
        builder.UseSetting("SCHEDULER_ENABLED", "false");
        builder.UseSetting("EMAIL_HOST", "");
        builder.UseSetting("AUTH_REQUESTS_PER_MINUTE", AuthRequestsPerMinute.ToString());

        builder.ConfigureServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Time));
            services.Replace(ServiceDescriptor.Singleton<IEmailSender>(Mail));
            services.ConfigureDbContext<MemoDb>(options => options.AddInterceptors(Commands));
        });
    }

    /// <summary>Sobe a API e aceita o convite do primeiro administrador.</summary>
    public async ValueTask InitializeAsync()
    {
        var invitation = Services.GetRequiredService<IEmailSender>() is FakeEmail mail
            ? mail.LinkSentTo(Email)
            : throw new InvalidOperationException("Sem e-mail falso.");

        await Scoped<InvitationService, AppUser>(service =>
            service.Accept(
                long.Parse(invitation["usuario"]),
                invitation["token"],
                "Filipe",
                Password
            )
        );

        Mail.Sent.Clear();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(webRoot, recursive: true);
        NpgsqlConnection.ClearAllPools();

        await using var admin = new NpgsqlConnection(ConnectionTo("postgres"));
        await admin.OpenAsync();

        await using var drop = new NpgsqlCommand(
            $"drop database if exists {database} with (force)",
            admin
        );
        await drop.ExecuteNonQueryAsync();
    }

    public async Task<TResult> Scoped<TService, TResult>(Func<TService, Task<TResult>> work)
        where TService : notnull
    {
        await using var scope = Services.CreateAsyncScope();

        return await work(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task Scoped<TService>(Func<TService, Task> work)
        where TService : notnull =>
        Scoped<TService, bool>(async service =>
        {
            await work(service);
            return true;
        });

    public Task<T> Db<T>(Func<MemoDb, Task<T>> work) => Scoped(work);

    public Task Routine() => Scoped<HourlyRoutine>(routine => routine.Run());

    public Task SendDue() => Scoped<ReminderSender>(sender => sender.SendDue());

    public Task<long> Owner() =>
        Db(db => db.Users.Where(u => u.Email == Email).Select(u => u.Id).FirstAsync());

    /// <summary>Um usuário que já aceitou o convite e tem a senha padrão dos testes.</summary>
    public async Task<long> NewUser(string email)
    {
        var link = await Scoped<InvitationService, Dictionary<string, string>>(async service =>
        {
            await service.Invite(email);
            return Mail.LinkSentTo(email);
        });
        var userId = long.Parse(link["usuario"]);

        await Scoped<InvitationService, AppUser>(service =>
            service.Accept(userId, link["token"], email.Split('@')[0], Password)
        );

        return userId;
    }

    public async Task<NewToken> NewToken(
        long? userId = null,
        string transport = "header",
        string[]? permissions = null
    )
    {
        var owner = userId ?? await Owner();
        var name = $"teste-{Guid.NewGuid():N}"[..20];

        return await Scoped<ClientService, NewToken>(s =>
            s.Create(owner, name, transport, permissions)
        );
    }

    public HttpClient Http(string? token = null, string userAgent = "claude-code/1.0")
    {
        var http = CreateClient();
        if (token is not null)
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token
            );
        }

        http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        return http;
    }

    /// <summary>Cliente MCP oficial. Token de URL vai no caminho.</summary>
    public async Task<Mcp> Connect(
        string? token = null,
        string transport = "header",
        string name = "claude-code",
        string userAgent = "claude-code/1.0"
    )
    {
        token ??= (await NewToken()).Token;

        var header = transport == "header";
        var http = Http(header ? token : null, userAgent);
        var options = new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, header ? "/mcp" : $"/mcp/{token}"),
            TransportMode = HttpTransportMode.StreamableHttp,
        };

        var client = await McpClient.CreateAsync(
            new HttpClientTransport(options, http, ownsHttpClient: true),
            new McpClientOptions
            {
                ClientInfo = new Implementation { Name = name, Version = "1.0" },
            }
        );

        return new Mcp(client);
    }

    private static string ConnectionTo(string databaseName) =>
        new NpgsqlConnectionStringBuilder(ConnectionStrings.Parse(PostgresServer))
        {
            Database = databaseName,
        }.ConnectionString;
}
