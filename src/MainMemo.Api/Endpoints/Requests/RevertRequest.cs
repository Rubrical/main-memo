namespace MainMemo.Api.Endpoints;

public record RevertRequest(int ExpectedVersion, int ToVersion);
