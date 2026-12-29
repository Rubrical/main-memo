namespace MainMemo.Api.Endpoints;

public record AcceptInvitationRequest(long UserId, string Token, string DisplayName, string Password);
