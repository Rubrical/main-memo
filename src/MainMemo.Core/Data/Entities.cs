namespace MainMemo.Core.Data;

public class AppUser
{
    public long Id { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public string TimeZone { get; set; } = "America/Sao_Paulo";
    public DateTimeOffset CreatedAt { get; set; }
}

public class Workspace
{
    public long Id { get; set; }
    public required string Kind { get; set; }
    public required string Name { get; set; }
    public long CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class WorkspaceMember
{
    public long WorkspaceId { get; set; }
    public long UserId { get; set; }
    public required string Role { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
}

public class ApiClient
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public required string Name { get; set; }
    public required string Transport { get; set; }
    public required byte[] TokenHash { get; set; }
    public required string TokenPrefix { get; set; }
    public required string[] Permissions { get; set; }
    public string Status { get; set; } = "active";
    public string? BoundClientName { get; set; }
    public string[] BoundUaFamilies { get; set; } = [];
    public DateTimeOffset? BoundAt { get; set; }
    public string? BlockedReason { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class SecurityEvent
{
    public long Id { get; set; }
    public long? ClientId { get; set; }
    public required string Kind { get; set; }
    public string Detail { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Campos comuns de área, tópico e subtópico.</summary>
public abstract class Node
{
    public long Id { get; set; }
    public long WorkspaceId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public long CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class Area : Node;
public class Topic : Node { public long AreaId { get; set; } }
public class Subtopic : Node { public long TopicId { get; set; } }

public class Memory
{
    public long Id { get; set; }
    public long WorkspaceId { get; set; }
    public long SubtopicId { get; set; }
    public required string Content { get; set; }
    public bool External { get; set; }
    public int Version { get; set; } = 1;
    public long CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public long UpdatedBy { get; set; }
    public long? UpdatedVia { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public long? DeletedBy { get; set; }
}

public class MemoryLink
{
    public long WorkspaceId { get; set; }
    public long SourceId { get; set; }
    public long TargetId { get; set; }
    public required string Kind { get; set; }
    public int Position { get; set; }
    public long CreatedBy { get; set; }
    public long? CreatedVia { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class MemoryVersion
{
    public long MemoryId { get; set; }
    public int Version { get; set; }
    public required string Content { get; set; }
    public bool External { get; set; }
    public DateTimeOffset WrittenAt { get; set; }
    public long WrittenBy { get; set; }
    public long? WrittenVia { get; set; }
}

public class AuditEvent
{
    public long Id { get; set; }
    public long WorkspaceId { get; set; }
    public required string Entity { get; set; }
    public long EntityId { get; set; }
    public required string Action { get; set; }
    public int? Version { get; set; }
    public long? RelatedId { get; set; }
    public long? ActorId { get; set; }
    public long? ClientId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class Job
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public required string Kind { get; set; }
    public required string Title { get; set; }
    public string? Body { get; set; }
    public required string Status { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public string? TimeZone { get; set; }
    public string Recurrence { get; set; } = "none";
    public DateTime? AnchorLocal { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? SendingSince { get; set; }
    public DateTimeOffset? LastSentAt { get; set; }
    public string? LastError { get; set; }
    public string? Result { get; set; }
    public int Version { get; set; } = 1;
    public long? CreatedVia { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
