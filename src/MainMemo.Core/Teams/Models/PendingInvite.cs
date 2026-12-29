namespace MainMemo.Core.Teams;

public record PendingInvite(long Id, string Email, string Role, DateTimeOffset ExpiresAt);
