using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using MainMemo.Api.Auth;
using MainMemo.Core;
using ModelContextProtocol.Protocol;

namespace MainMemo.Api.Mcp;

public static class McpSetup
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver(),
    };

    public static void AddMemoMcp(this IServiceCollection services)
    {
        services.AddScoped(p => p.GetRequiredService<IHttpContextAccessor>().HttpContext?.Items[typeof(Actor)] as Actor
            ?? throw new InvalidOperationException("Sem ator autenticado."));
        services.AddMcpServer()
            .WithHttpTransport(o => o.Stateless = true)
            .WithTools<MemoryTools>(Json)
            .WithTools<JobTools>(Json)
            .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (context, cancellation) =>
            {
                try { return await next(context, cancellation); }
                catch (Exception e) when (ApiErrorBody.From(e) is not null)
                {
                    var body = JsonSerializer.Serialize(ApiErrorBody.From(e), Json);
                    return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = body }] };
                }
            }));
    }
}
