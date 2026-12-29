namespace MainMemo.Core.Jobs;

public record ReminderRequest(
    string Title,
    string? Body,
    string LocalDateTime,
    string? TimeZone = null,
    string? Recurrence = null);
