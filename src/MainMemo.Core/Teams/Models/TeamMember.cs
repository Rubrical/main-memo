namespace MainMemo.Core.Teams;

public record TeamMember(long UserId, string DisplayName, string Email, string Role, DateTimeOffset JoinedAt);
