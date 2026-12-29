namespace MainMemo.Api.Endpoints;

public record ResetPasswordRequest(long UserId, string Token, string Password);
