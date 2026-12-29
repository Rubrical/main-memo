namespace MainMemo.Api.Endpoints;

public record ConfirmEmailRequest(long UserId, string Email, string Token);
