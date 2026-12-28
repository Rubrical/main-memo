using System.Text.Json;
using MainMemo.Core;
using MainMemo.Core.Auth;

namespace MainMemo.Api.Auth;

/// <summary>TK-16: tira o token do caminho antes de qualquer roteamento ou log.</summary>
public class UrlTokenMiddleware(RequestDelegate next)
{
    public const string Item = "url-token";

    public Task Invoke(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/mcp", out var rest) && rest.Value is { Length: > 1 } value)
        {
            context.Items[Item] = value.Trim('/');
            context.Request.Path = "/mcp";
        }
        return next(context);
    }
}

public class McpAuthMiddleware(RequestDelegate next, ClientRegistry registry, RateLimiter limiter, TimeProvider time)
{
    public async Task Invoke(HttpContext context, ClientService clients)
    {
        var fromUrl = context.Items[UrlTokenMiddleware.Item] as string;
        var header = context.Request.Headers.Authorization.ToString();
        var token = fromUrl ?? (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null);
        var client = token is null ? null : registry.Find(token);
        // TK-04: token de header só vale no header; de URL, só na URL.
        if (client is null || client.Transport != (fromUrl is null ? "header" : "url"))
        {
            var allowed = limiter.Allow($"ip:{context.Connection.RemoteIpAddress}", 10);
            context.Response.StatusCode = !allowed ? 429 : fromUrl is null ? 401 : 404;
            return;
        }
        if (client.Status == "blocked") context.Response.StatusCode = 403;
        else if (!limiter.Allow($"token:{client.Id}", 60)) context.Response.StatusCode = 429; // TK-08
        else if (!await clients.Verify(client, await ClientName(context.Request), Family(context.Request))) context.Response.StatusCode = 403;
        else
        {
            registry.Touch(client.Id, time.GetUtcNow());
            context.Items[typeof(Actor)] = new Actor(client.UserId, client.Id, client.Permissions);
            await next(context);
        }
    }

    /// <summary>Família do User-Agent: o texto antes da primeira "/".</summary>
    private static string? Family(HttpRequest request) => request.Headers.UserAgent.ToString().Split('/')[0].Trim().ToLowerInvariant();

    /// <summary>clientInfo.name: em _meta (protocolo novo) ou no initialize (clientes antigos).</summary>
    private static async Task<string?> ClientName(HttpRequest request)
    {
        if (!HttpMethods.IsPost(request.Method)) return null;
        request.EnableBuffering();
        try
        {
            using var json = await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted);
            if (Get(json.RootElement, "params") is not { } parameters) return null;
            var info = Get(parameters, "_meta") is { } meta && Get(meta, "io.modelcontextprotocol/clientInfo") is { } declared ? declared : Get(parameters, "clientInfo");
            return info is { } i && Get(i, "name") is { ValueKind: JsonValueKind.String } name && name.GetString() is { Length: > 0 } text ? text : null;
        }
        catch (JsonException) { return null; }
        finally { request.Body.Position = 0; }

        static JsonElement? Get(JsonElement e, string property) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(property, out var value) ? value : null;
    }
}
