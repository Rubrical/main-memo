namespace MainMemo.Api.Endpoints;

public record ClientRequest(string Name, string Transport, string[]? Permissions);
