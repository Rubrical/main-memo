using Serilog;

namespace MainMemo.Api.Hosting;

/// <summary>Console (para o "docker logs") e um arquivo por dia, guardado por um mês.</summary>
public static class Logs
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(30);
    private const long MaxFileBytes = 50 * 1024 * 1024;

    public static void AddLogs(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();

        builder.Services.AddSerilog(
            (services, logger) => Configure(logger, services.GetRequiredService<IConfiguration>()),
            preserveStaticLogger: true,
            writeToProviders: true); // quem registrar um provider próprio, como os testes, continua recebendo
    }

    /// <summary>Os níveis vêm da seção "Serilog" do appsettings.json. LOG_DIR muda a pasta.</summary>
    private static void Configure(LoggerConfiguration logger, IConfiguration config) =>
        logger
            .ReadFrom.Configuration(config)
            .WriteTo.Console()
            .WriteTo.File(
                Path.Combine(config["LOG_DIR"] ?? "logs", "main-memo-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileTimeLimit: Retention,
                retainedFileCountLimit: null,
                fileSizeLimitBytes: MaxFileBytes,
                rollOnFileSizeLimit: true);
}
