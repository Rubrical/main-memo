using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using MainMemo.Core.Email;
using MainMemo.Core.Jobs;
using MainMemo.Core.Knowledge;
using MainMemo.Core.RateLimiting;
using MainMemo.Core.Teams;
using MainMemo.Core.Users;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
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
            .AddJobs()
            .AddAccounts()
            .AddTeams();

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

    private static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddDataProtection().SetApplicationName("main-memo").PersistKeysToDbContext<MemoDb>();

        services
            .AddIdentityCore<AppUser>(ConfigureIdentity)
            .AddEntityFrameworkStores<MemoDb>()
            .AddErrorDescriber<PortugueseIdentityErrors>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<InvitationTokenProvider>(InvitationTokenProvider.ProviderName);

        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));
        services.Configure<InvitationTokenOptions>(o => o.TokenLifespan = TimeSpan.FromDays(7));

        return services
            .AddScoped<UserDirectory>()
            .AddScoped<Links>()
            .AddScoped<AccountEmails>()
            .AddScoped<InvitationService>()
            .AddScoped<SignInService>()
            .AddScoped<PasswordService>()
            .AddScoped<ProfileService>()
            .AddScoped<UserAdminService>()
            .AddScoped<FirstAdmin>();
    }

    private static void ConfigureIdentity(IdentityOptions options)
    {
        // Comprimento vale mais que regras de composição.
        options.Password.RequiredLength = 10;
        options.Password.RequiredUniqueChars = 4;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    }

    private static IServiceCollection AddTeams(this IServiceCollection services) =>
        services
            .AddScoped<TeamAccess>()
            .AddScoped<TeamService>()
            .AddScoped<TeamInvitationService>();

    private static IServiceCollection AddJobs(this IServiceCollection services) =>
        services
            .AddSingleton<ReminderQueue>()
            .AddScoped<JobService>()
            .AddScoped<ReminderSender>()
            .AddScoped<HourlyRoutine>();
}
