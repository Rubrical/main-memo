namespace MainMemo.Core.Data;

public class WorkspaceMember
{
    public long WorkspaceId { get; set; }
    public long UserId { get; set; }
    public required string Role { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
}
