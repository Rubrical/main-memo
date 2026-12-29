namespace MainMemo.Core.Data;

/// <summary>Convite para uma equipe: 7 dias, uso único e vinculado ao e-mail (RN-33).</summary>
public class WorkspaceInvite
{
    public long Id { get; set; }
    public long WorkspaceId { get; set; }
    public required string Email { get; set; }
    public required string Role { get; set; }
    public required byte[] TokenHash { get; set; }
    public long InvitedBy { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
