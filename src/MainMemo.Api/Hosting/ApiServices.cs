using MainMemo.Api.Auth;
using MainMemo.Api.Mcp;
using MainMemo.Core;
using MainMemo.Core.Jobs;
using Microsoft.AspNetCore.HttpOverrides;

namespace MainMemo.Api.Hosting;

public static class ApiServices
{
    public static void AddApiServices(this WebApplicationBuilder builder)
    {
        var services = builder.Services;

        builder.AddLogs(); // TK-18: o ASP.NET fica em Warning, sem registrar URLs
        services.AddMainMemo();
        services.AddHttpContextAccessor();
        services.AddSessionCookie();
        services.AddOpenApi();
        services.AddMemoMcp();
        services.Configure<ForwardedHeadersOptions>(TrustReverseProxy);

        if (builder.Configuration.GetValue("SCHEDULER_ENABLED", true))
        {
            services.AddHostedService<Scheduler>();
        }
    }

    /// <summary>
    /// A porta da API só é publicada em 127.0.0.1: quem chega é o nginx do servidor, e o que ele informa vale.
    /// </summary>
    private static void TrustReverseProxy(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    }
}
