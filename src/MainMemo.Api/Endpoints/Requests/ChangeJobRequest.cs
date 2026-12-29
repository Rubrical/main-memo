namespace MainMemo.Api.Endpoints;

public record ChangeJobRequest(int ExpectedVersion, string? Result);
