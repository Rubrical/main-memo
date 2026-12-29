using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace MainMemo.Tests;

public class Mcp(McpClient client) : IAsyncDisposable
{
    public McpClient Client => client;

    /// <summary>Chama a ferramenta e devolve o JSON, erro inclusive.</summary>
    public async Task<ToolResult> Try(string tool, object? args = null)
    {
        var arguments = args
            ?.GetType()
            .GetProperties()
            .ToDictionary(p => p.Name, p => p.GetValue(args));
        var result = await client.CallToolAsync(tool, arguments);
        var text = result.Content.OfType<TextContentBlock>().First().Text;

        var isJson = text.StartsWith('{') || text.StartsWith('[');
        var body = isJson
            ? JsonDocument.Parse(text).RootElement
            : JsonSerializer.SerializeToElement(text);

        return new(result.IsError == true, body);
    }

    public async Task<JsonElement> Call(string tool, object? args = null)
    {
        var result = await Try(tool, args);
        Assert.False(result.IsError, $"{tool}: {result.Body}");

        return result.Body;
    }

    public async Task<long> Subtopic(
        string subtopic,
        string topic = "Main Memo",
        string area = "Projetos"
    )
    {
        var ids = await Call(
            "subtopic_ensure",
            new
            {
                area,
                topic,
                subtopic,
            }
        );

        return ids.GetProperty("subtopic_id").GetInt64();
    }

    public async Task<long> Write(long subtopic, string content)
    {
        var written = await Call("memory_write", new { subtopic_id = subtopic, content });

        return written.GetProperty("id").GetInt64();
    }

    public ValueTask DisposeAsync() => client.DisposeAsync();
}
