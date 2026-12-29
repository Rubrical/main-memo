using MainMemo.Api.Auth;
using MainMemo.Api.Mcp;
using MainMemo.Core;
using MainMemo.Core.Jobs;
using Microsoft.AspNetCore.HttpOverrides;

namespace MainMemo.Api.Hosting;

public static class ApiServices
{
    private static readonly string[] PrivateNetworks = ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16"];

    public static void AddApiServices(this WebApplicationBuilder builder)
    {
        var services = builder.Services;

        services.AddMainMemo();
        services.AddHttpContextAccessor();
        services.AddSingleton<IAccessKeys, CloudflareAccessKeys>().AddHttpClient();
        services.AddOpenApi();
        services.AddMemoMcp();
        services.Configure<ForwardedHeadersOptions>(TrustReverseProxy);

        if (builder.Configuration.GetValue("SCHEDULER_ENABLED", true))
        {
            services.AddHostedService<Scheduler>();
        }
    }

    private static void TrustReverseProxy(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;

        foreach (var network in PrivateNetworks)
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }
    }
}
