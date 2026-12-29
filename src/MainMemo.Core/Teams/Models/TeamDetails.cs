namespace MainMemo.Core.Teams;

/// <param name="Invitations">Só preenchido para admins da equipe.</param>
public record TeamDetails(
    long Id,
    string Name,
    string MyRole,
    List<TeamMember> Members,
    List<PendingInvite> Invitations);
