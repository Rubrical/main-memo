using System.Text.Json;
using MainMemo.Api.Errors;
using MainMemo.Core;
using ModelContextProtocol.Protocol;

namespace MainMemo.Api.Mcp;

public static class McpSetup
{
    public static void AddMemoMcp(this IServiceCollection services)
    {
        services.AddScoped(CurrentActor);

        services.AddMcpServer()
            .WithHttpTransport(transport => transport.Stateless = true)
            .WithTools<StructureTools>(McpJson.Options)
            .WithTools<ReadingTools>(McpJson.Options)
            .WithTools<WritingTools>(McpJson.Options)
            .WithTools<JobTools>(McpJson.Options)
            .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (context, cancellation) =>
            {
                try
                {
                    return await next(context, cancellation);
                }
                catch (Exception error) when (ApiError.From(error) is not null)
                {
                    return ToToolResult(ApiError.From(error)!);
                }
            }));
    }

    private static Actor CurrentActor(IServiceProvider services)
    {
        var context = services.GetRequiredService<IHttpContextAccessor>().HttpContext;

        return context?.Items[typeof(Actor)] as Actor ?? throw new InvalidOperationException("Sem ator autenticado.");
    }

    private static CallToolResult ToToolResult(ApiError error) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = JsonSerializer.Serialize(error, McpJson.Options) }],
    };
}
