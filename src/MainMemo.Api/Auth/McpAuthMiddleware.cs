using MainMemo.Core;
using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using MainMemo.Core.RateLimiting;

namespace MainMemo.Api.Auth;

/// <summary>Autentica o cliente MCP pelo token e define o ator da requisição.</summary>
public class McpAuthMiddleware(RequestDelegate next, ClientRegistry registry, RateLimiter limiter, TimeProvider time)
{
    private const int RequestsPerMinute = 60;
    private const int FailuresPerMinute = 10;

    public async Task Invoke(HttpContext context, ClientBinding binding)
    {
        var urlToken = context.Items[UrlTokenMiddleware.Item] as string;
        var client = FindClient(context, urlToken);

        if (client is null)
        {
            context.Response.StatusCode = RejectUnknown(context, fromUrl: urlToken is not null);
            return;
        }

        var rejection = await Reject(context, client, binding);
        if (rejection is { } status)
        {
            context.Response.StatusCode = status;
            return;
        }

        registry.Touch(client.Id, time.GetUtcNow());
        context.Items[typeof(Actor)] = new Actor(client.UserId, client.Id, client.Permissions);
        await next(context);
    }

    /// <summary>TK-04: token de header só vale no header; de URL, só na URL.</summary>
    private ApiClient? FindClient(HttpContext context, string? urlToken)
    {
        var token = urlToken ?? BearerToken(context.Request);
        var client = token is null ? null : registry.Find(token);
        var transport = urlToken is null ? Transport.Header : Transport.Url;

        return client?.Transport == transport ? client : null;
    }

    private static string? BearerToken(HttpRequest request)
    {
        const string scheme = "Bearer ";
        var header = request.Headers.Authorization.ToString();

        return header.StartsWith(scheme, StringComparison.OrdinalIgnoreCase) ? header[scheme.Length..].Trim() : null;
    }

    /// <summary>Uma URL inválida responde 404, para não confirmar que ali existe algo.</summary>
    private int RejectUnknown(HttpContext context, bool fromUrl)
    {
        var allowed = limiter.Allow($"ip:{context.Connection.RemoteIpAddress}", FailuresPerMinute);
        if (!allowed) return StatusCodes.Status429TooManyRequests;

        return fromUrl ? StatusCodes.Status404NotFound : StatusCodes.Status401Unauthorized;
    }

    private async Task<int?> Reject(HttpContext context, ApiClient client, ClientBinding binding)
    {
        if (client.Status == ClientStatus.Blocked) return StatusCodes.Status403Forbidden;

        if (!limiter.Allow($"token:{client.Id}", RequestsPerMinute)) // TK-08
        {
            return StatusCodes.Status429TooManyRequests;
        }

        var name = await ClientNameReader.Read(context.Request);
        var family = ClientNameReader.UserAgentFamily(context.Request);

        return await binding.Verify(client, name, family) ? null : StatusCodes.Status403Forbidden;
    }
}
