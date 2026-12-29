using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using MainMemo.Core.Email;
using MainMemo.Core.Jobs;
using MainMemo.Core.Knowledge;
using MainMemo.Core.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MainMemo.Core;

public static class ServiceRegistration
{
    public static IServiceCollection AddMainMemo(this IServiceCollection services) =>
        services
            .AddMemoDatabase()
            .AddInfrastructure()
            .AddKnowledge()
            .AddClients()
            .AddJobs();

    private static IServiceCollection AddMemoDatabase(this IServiceCollection services) =>
        services.AddDbContext<MemoDb>((provider, options) =>
        {
            var url = provider.GetRequiredService<IConfiguration>()["DATABASE_URL"]
                ?? throw new InvalidOperationException("Defina DATABASE_URL.");

            options.UseNpgsql(ConnectionStrings.Parse(url), npgsql => npgsql.EnableRetryOnFailure(3));
        });

    private static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<RateLimiter>()
            .AddSingleton(CreateEmailSender);

    private static IEmailSender CreateEmailSender(IServiceProvider provider)
    {
        var host = provider.GetRequiredService<IConfiguration>()["EMAIL_HOST"];

        return string.IsNullOrEmpty(host)
            ? ActivatorUtilities.CreateInstance<LogEmailSender>(provider)
            : ActivatorUtilities.CreateInstance<SmtpEmailSender>(provider);
    }

    private static IServiceCollection AddKnowledge(this IServiceCollection services) =>
        services
            .AddScoped<WorkspaceAccess>()
            .AddScoped<AuditTrail>()
            .AddScoped<IndexService>()
            .AddScoped<StructureService>()
            .AddScoped<LinkService>()
            .AddScoped<MemoryService>()
            .AddScoped<TrashService>()
            .AddScoped<ReadService>()
            .AddScoped<SearchService>()
            .AddScoped<HistoryService>();

    private static IServiceCollection AddClients(this IServiceCollection services) =>
        services
            .AddSingleton<ClientRegistry>()
            .AddScoped<SecurityLog>()
            .AddScoped<ClientService>()
            .AddScoped<ClientBinding>();

    private static IServiceCollection AddJobs(this IServiceCollection services) =>
        services
            .AddSingleton<ReminderQueue>()
            .AddScoped<JobService>()
            .AddScoped<ReminderSender>()
            .AddScoped<HourlyRoutine>();
}
