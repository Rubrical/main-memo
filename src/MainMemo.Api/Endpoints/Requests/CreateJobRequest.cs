namespace MainMemo.Api.Endpoints;

public record CreateJobRequest(
    string Kind,
    string Title,
    string? Body,
    string? LocalDatetime,
    string? TimeZone,
    string? Recurrence);
