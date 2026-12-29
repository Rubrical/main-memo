using System.Text.Json;

namespace MainMemo.Tests;

public record ToolResult(bool IsError, JsonElement Body)
{
    public string Code => Body.GetProperty("code").GetString()!;
    public long Id => Body.GetProperty("id").GetInt64();
}
