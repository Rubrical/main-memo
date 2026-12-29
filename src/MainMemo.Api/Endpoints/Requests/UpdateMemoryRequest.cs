namespace MainMemo.Api.Endpoints;

public record UpdateMemoryRequest(int ExpectedVersion, string Content, bool? External);
