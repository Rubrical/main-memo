using MainMemo.Core.Data;

namespace MainMemo.Core.Jobs;

public record JobSummary(
    long Id,
    string Kind,
    string Title,
    string? Body,
    string Status,
    DateTimeOffset? DueAt,
    string? DueText,
    string? TimeZone,
    string Recurrence,
    int Version,
    string? Result,
    string? LastError,
    DateTimeOffset CreatedAt)
{
    public static JobSummary From(Job job) => new(
        job.Id,
        job.Kind,
        job.Title,
        job.Body,
        job.Status,
        job.DueAt,
        job.DueAt is { } due ? DateDescriber.Describe(due, job.TimeZone!) : null,
        job.TimeZone,
        job.Recurrence,
        job.Version,
        job.Result,
        job.LastError,
        job.CreatedAt);
}
