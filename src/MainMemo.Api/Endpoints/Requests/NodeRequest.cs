namespace MainMemo.Api.Endpoints;

public record NodeRequest(long? WorkspaceId, long? AreaId, long? TopicId, string? Name, string? Description);
