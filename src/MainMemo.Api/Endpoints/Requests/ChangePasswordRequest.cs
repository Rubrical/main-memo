namespace MainMemo.Api.Endpoints;

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
