namespace MainMemo.Core.Data;

/// <summary>Campos comuns de área, tópico e subtópico.</summary>
public abstract class Node
{
    public long Id { get; set; }
    public long WorkspaceId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public long CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
