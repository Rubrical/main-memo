using System.Text.Json;

namespace MainMemo.Api.Auth;

/// <summary>Os dois sinais que o cliente declara sobre si.</summary>
public static class ClientNameReader
{
    private const string MetaClientInfo = "io.modelcontextprotocol/clientInfo";

    /// <summary>O texto do User-Agent antes da primeira "/", em minúsculas.</summary>
    public static string UserAgentFamily(HttpRequest request) =>
        request.Headers.UserAgent.ToString().Split('/')[0].Trim().ToLowerInvariant();

    /// <summary>clientInfo.name: em _meta (protocolo novo) ou no initialize (clientes antigos).</summary>
    public static async Task<string?> Read(HttpRequest request)
    {
        if (!HttpMethods.IsPost(request.Method)) return null;

        request.EnableBuffering();
        try
        {
            var cancellation = request.HttpContext.RequestAborted;
            using var json = await JsonDocument.ParseAsync(request.Body, cancellationToken: cancellation);

            return NameIn(json.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
        finally
        {
            request.Body.Position = 0;
        }
    }

    private static string? NameIn(JsonElement message)
    {
        if (Property(message, "params") is not { } parameters) return null;

        var info = Property(parameters, "_meta") is { } meta && Property(meta, MetaClientInfo) is { } declared
            ? declared
            : Property(parameters, "clientInfo");

        if (info is not { } value || Property(value, "name") is not { ValueKind: JsonValueKind.String } name)
        {
            return null;
        }

        return name.GetString() is { Length: > 0 } text ? text : null;
    }

    private static JsonElement? Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;
}
