using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

public class StructureService(MemoDb db, Access access, TimeProvider time)
{
    public async Task<WorkspaceIndex> Index(Actor actor, long? workspaceId = null, long? areaId = null, long? topicId = null)
    {
        actor.Require(Actor.Read);
        var workspace = workspaceId ?? (areaId is { } a ? (await access.Node<Area>(actor, a)).WorkspaceId
            : topicId is { } t ? (await access.Node<Topic>(actor, t)).WorkspaceId : await access.Personal(actor));
        await access.Role(actor, workspace);
        var areas = await db.Areas.Where(x => x.WorkspaceId == workspace && (areaId == null || x.Id == areaId)).OrderBy(x => x.Name).ToListAsync();
        var topics = await db.Topics.Where(x => x.WorkspaceId == workspace && (topicId == null || x.Id == topicId)).OrderBy(x => x.Name).ToListAsync();
        var subtopics = await db.Subtopics.Where(x => x.WorkspaceId == workspace).OrderBy(x => x.Name).ToListAsync();
        var counts = await db.Memories.Where(m => m.WorkspaceId == workspace && m.DeletedAt == null)
            .GroupBy(m => m.SubtopicId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        var tree = areas.Select(area =>
        {
            var children = topics.Where(t => t.AreaId == area.Id).Select(topic =>
            {
                var subs = subtopics.Where(s => s.TopicId == topic.Id).Select(s => new IndexSubtopic(s.Id, s.Name, s.Description, counts.GetValueOrDefault(s.Id))).ToList();
                return new IndexTopic(topic.Id, topic.Name, topic.Description, subs.Sum(s => s.Memories), subs);
            }).ToList();
            return new IndexArea(area.Id, area.Name, area.Description, children.Sum(t => t.Memories), children);
        }).Where(area => topicId == null || area.Topics.Count > 0).ToList();
        return new WorkspaceIndex(workspace, tree);
    }

    /// <summary>Busca cada nível pelo nome e cria só o que faltar (RN-02).</summary>
    public async Task<EnsureResult> Ensure(Actor actor, string area, string topic, string subtopic, long? workspaceId = null)
    {
        actor.Require(Actor.Write);
        var (areaName, topicName, subtopicName) = (TextRules.Name(area, "nome da área"), TextRules.Name(topic, "nome do tópico"), TextRules.Name(subtopic, "nome do subtópico"));
        var workspace = workspaceId ?? await access.Personal(actor);
        await access.Role(actor, workspace);
        return await db.InTransaction(async () =>
        {
            var created = new List<string>();
            var a = await FindOrAdd(db.Areas.Where(x => x.WorkspaceId == workspace), new Area { Name = areaName }, "area", actor, workspace, created);
            var t = await FindOrAdd(db.Topics.Where(x => x.AreaId == a.Id), new Topic { Name = topicName, AreaId = a.Id }, "topic", actor, workspace, created);
            var s = await FindOrAdd(db.Subtopics.Where(x => x.TopicId == t.Id), new Subtopic { Name = subtopicName, TopicId = t.Id }, "subtopic", actor, workspace, created);
            return new EnsureResult(a.Id, t.Id, s.Id, created);
        });
    }

    public Task<Area> CreateArea(Actor actor, long workspaceId, string name, string? description) =>
        Create(actor, workspaceId, db.Areas.Where(x => x.WorkspaceId == workspaceId), new Area { Name = name, Description = description }, "area");

    public async Task<Topic> CreateTopic(Actor actor, long areaId, string name, string? description)
    {
        var area = await access.Node<Area>(actor, areaId);
        return await Create(actor, area.WorkspaceId, db.Topics.Where(x => x.AreaId == areaId), new Topic { Name = name, Description = description, AreaId = areaId }, "topic");
    }

    public async Task<Subtopic> CreateSubtopic(Actor actor, long topicId, string name, string? description)
    {
        var topic = await access.Node<Topic>(actor, topicId);
        return await Create(actor, topic.WorkspaceId, db.Subtopics.Where(x => x.TopicId == topicId), new Subtopic { Name = name, Description = description, TopicId = topicId }, "subtopic");
    }

    /// <summary>RN-04 e RN-06: renomear e mover, só pelo painel e dentro do mesmo workspace.</summary>
    public async Task<T> Update<T>(Actor actor, long id, string? name, string? description, long? parentId) where T : Node
    {
        actor.RequirePanel();
        return await db.InTransaction(async () =>
        {
            var node = await access.Node<T>(actor, id);
            await access.RequireAdmin(actor, node.WorkspaceId);
            if (name is not null) node.Name = TextRules.Name(name);
            if (description is not null) node.Description = TextRules.Optional(description, 300, "descrição");
            var moved = false;
            if (parentId is { } parent && node is Topic topic && topic.AreaId != parent)
            {
                await SameWorkspace<Area>(actor, parent, node.WorkspaceId);
                (topic.AreaId, moved) = (parent, true);
            }
            if (parentId is { } newTopic && node is Subtopic sub && sub.TopicId != newTopic)
            {
                await SameWorkspace<Topic>(actor, newTopic, node.WorkspaceId);
                (sub.TopicId, moved) = (newTopic, true);
            }
            var clash = node switch
            {
                Area => db.Areas.Where(x => x.WorkspaceId == node.WorkspaceId).Cast<Node>(),
                Topic t => db.Topics.Where(x => x.AreaId == t.AreaId),
                _ => db.Subtopics.Where(x => x.TopicId == ((Subtopic)(Node)node).TopicId),
            };
            var newName = node.Name;
            if (await clash.AnyAsync(x => x.Id != node.Id && MemoDb.NameKey(x.Name) == MemoDb.NameKey(newName)))
                throw new DomainException("duplicate", "Já existe um item com esse nome no mesmo lugar.");
            Audit(actor, node.WorkspaceId, typeof(T).Name.ToLowerInvariant(), node.Id, moved ? "moved" : "updated");
            return node;
        });
    }

    /// <summary>RN-05: só exclui vazio, contando a lixeira. Exclusão definitiva.</summary>
    public async Task<bool> Delete<T>(Actor actor, long id) where T : Node
    {
        actor.RequirePanel();
        return await db.InTransaction(async () =>
        {
            var node = await access.Node<T>(actor, id);
            await access.RequireAdmin(actor, node.WorkspaceId);
            var used = node switch
            {
                Area => await db.Topics.AnyAsync(x => x.AreaId == id),
                Topic => await db.Subtopics.AnyAsync(x => x.TopicId == id),
                _ => await db.Memories.AnyAsync(x => x.SubtopicId == id),
            };
            if (used) throw DomainException.Validation("Só é possível excluir quando está vazio, inclusive sem memórias na lixeira.");
            db.Remove(node);
            Audit(actor, node.WorkspaceId, typeof(T).Name.ToLowerInvariant(), id, "deleted");
            return true;
        });
    }

    private async Task SameWorkspace<T>(Actor actor, long id, long workspaceId) where T : Node
    {
        if ((await access.Node<T>(actor, id)).WorkspaceId != workspaceId) throw DomainException.Validation("Só é possível mover dentro do mesmo workspace.");
    }

    private async Task<T> Create<T>(Actor actor, long workspaceId, IQueryable<T> siblings, T node, string entity) where T : Node
    {
        actor.Require(Actor.Write);
        await access.Role(actor, workspaceId);
        node.Name = TextRules.Name(node.Name);
        node.Description = TextRules.Optional(node.Description, 300, "descrição");
        return await db.InTransaction(() => FindOrAdd(siblings, node, entity, actor, workspaceId, []));
    }

    private async Task<T> FindOrAdd<T>(IQueryable<T> siblings, T node, string entity, Actor actor, long workspaceId, List<string> created) where T : Node
    {
        var name = node.Name;
        if (await siblings.FirstOrDefaultAsync(x => MemoDb.NameKey(x.Name) == MemoDb.NameKey(name)) is { } existing) return existing;
        (node.Id, node.WorkspaceId, node.CreatedBy, node.CreatedAt) = (0, workspaceId, actor.UserId, time.GetUtcNow());
        db.Add(node);
        await db.SaveChangesAsync();
        Audit(actor, workspaceId, entity, node.Id, "created");
        created.Add(entity);
        return node;
    }

    private void Audit(Actor actor, long workspaceId, string entity, long id, string action) => db.Events.Add(new AuditEvent
    {
        WorkspaceId = workspaceId, Entity = entity, EntityId = id, Action = action, ActorId = actor.UserId, ClientId = actor.ClientId, CreatedAt = time.GetUtcNow(),
    });
}
