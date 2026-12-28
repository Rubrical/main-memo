using MainMemo.Core.Auth;
using MainMemo.Core.Data;
using MainMemo.Core.Email;
using MainMemo.Core.Jobs;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MainMemo.Core;

public static class Services
{
    public static IServiceCollection AddMainMemo(this IServiceCollection services)
    {
        services.AddDbContext<MemoDb>((provider, options) => options.UseNpgsql(
            MemoDb.ConnectionString(provider.GetRequiredService<IConfiguration>()["DATABASE_URL"] ?? throw new InvalidOperationException("Defina DATABASE_URL.")),
            npgsql => npgsql.EnableRetryOnFailure(3)));
        services.AddSingleton(TimeProvider.System).AddSingleton<ClientRegistry>().AddSingleton<RateLimiter>().AddSingleton<ReminderQueue>();
        services.AddSingleton<IEmailSender>(provider => string.IsNullOrEmpty(provider.GetRequiredService<IConfiguration>()["EMAIL_HOST"])
            ? ActivatorUtilities.CreateInstance<LogEmailSender>(provider) : ActivatorUtilities.CreateInstance<SmtpEmailSender>(provider));
        return services.AddScoped<Access>().AddScoped<StructureService>().AddScoped<LinkService>().AddScoped<MemoryService>().AddScoped<ReadService>()
            .AddScoped<ClientService>().AddScoped<JobService>().AddScoped<ReminderSender>().AddScoped<HourlyRoutine>();
    }
}
