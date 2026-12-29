using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Árvore de um workspace: áreas, tópicos e subtópicos com contagem de memórias, sem conteúdo.</summary>
public class IndexService(MemoDb db, WorkspaceAccess access)
{
    public async Task<WorkspaceIndex> Build(Actor actor, long? workspaceId = null, long? areaId = null, long? topicId = null)
    {
        actor.Require(Permissions.Read);

        var workspace = await ResolveWorkspace(actor, workspaceId, areaId, topicId);
        await access.RoleIn(actor, workspace);

        var areas = await db.Areas
            .Where(area => area.WorkspaceId == workspace && (areaId == null || area.Id == areaId))
            .OrderBy(area => area.Name)
            .ToListAsync();
        var topics = await db.Topics
            .Where(topic => topic.WorkspaceId == workspace && (topicId == null || topic.Id == topicId))
            .OrderBy(topic => topic.Name)
            .ToListAsync();
        var subtopics = await db.Subtopics
            .Where(subtopic => subtopic.WorkspaceId == workspace)
            .OrderBy(subtopic => subtopic.Name)
            .ToListAsync();
        var counts = await CountMemories(workspace);

        var tree = areas
            .Select(area => ToIndex(area, topics, subtopics, counts))
            .Where(area => topicId == null || area.Topics.Count > 0)
            .ToList();

        return new WorkspaceIndex(workspace, tree);
    }

    private async Task<long> ResolveWorkspace(Actor actor, long? workspaceId, long? areaId, long? topicId)
    {
        if (workspaceId is { } workspace) return workspace;
        if (areaId is { } area) return (await access.FindNode<Area>(actor, area)).WorkspaceId;
        if (topicId is { } topic) return (await access.FindNode<Topic>(actor, topic)).WorkspaceId;

        return await access.PersonalWorkspaceId(actor);
    }

    private Task<Dictionary<long, int>> CountMemories(long workspaceId) =>
        db.Memories
            .Where(memory => memory.WorkspaceId == workspaceId && memory.DeletedAt == null)
            .GroupBy(memory => memory.SubtopicId)
            .Select(group => new { SubtopicId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.SubtopicId, row => row.Count);

    private static IndexArea ToIndex(Area area, List<Topic> topics, List<Subtopic> subtopics, Dictionary<long, int> counts)
    {
        var children = topics
            .Where(topic => topic.AreaId == area.Id)
            .Select(topic => ToIndex(topic, subtopics, counts))
            .ToList();

        return new IndexArea(area.Id, area.Name, area.Description, children.Sum(topic => topic.Memories), children);
    }

    private static IndexTopic ToIndex(Topic topic, List<Subtopic> subtopics, Dictionary<long, int> counts)
    {
        var children = subtopics
            .Where(subtopic => subtopic.TopicId == topic.Id)
            .Select(subtopic => new IndexSubtopic(
                subtopic.Id, subtopic.Name, subtopic.Description, counts.GetValueOrDefault(subtopic.Id)))
            .ToList();

        return new IndexTopic(topic.Id, topic.Name, topic.Description, children.Sum(s => s.Memories), children);
    }
}
