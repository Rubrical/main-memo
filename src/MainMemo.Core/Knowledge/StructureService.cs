using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Criar, renomear, mover e excluir áreas, tópicos e subtópicos.</summary>
public class StructureService(MemoDb db, WorkspaceAccess access, AuditTrail audit, TimeProvider time)
{
    /// <summary>Busca cada nível pelo nome e cria só o que faltar (RN-02).</summary>
    public async Task<EnsureResult> Ensure(Actor actor, string area, string topic, string subtopic, long? workspaceId = null)
    {
        actor.Require(Permissions.Write);

        var areaName = TextRules.Name(area, "nome da área");
        var topicName = TextRules.Name(topic, "nome do tópico");
        var subtopicName = TextRules.Name(subtopic, "nome do subtópico");

        var workspace = workspaceId ?? await access.PersonalWorkspaceId(actor);
        await access.RoleIn(actor, workspace);

        return await db.InTransaction(async () =>
        {
            var created = new List<string>();

            var foundArea = await FindOrAdd(
                actor, workspace, db.Areas.Where(x => x.WorkspaceId == workspace),
                new Area { Name = areaName }, created);

            var foundTopic = await FindOrAdd(
                actor, workspace, db.Topics.Where(x => x.AreaId == foundArea.Id),
                new Topic { Name = topicName, AreaId = foundArea.Id }, created);

            var foundSubtopic = await FindOrAdd(
                actor, workspace, db.Subtopics.Where(x => x.TopicId == foundTopic.Id),
                new Subtopic { Name = subtopicName, TopicId = foundTopic.Id }, created);

            return new EnsureResult(foundArea.Id, foundTopic.Id, foundSubtopic.Id, created);
        });
    }

    public Task<Area> CreateArea(Actor actor, long workspaceId, string name, string? description) =>
        Create(
            actor, workspaceId, db.Areas.Where(x => x.WorkspaceId == workspaceId),
            new Area { Name = name, Description = description });

    public async Task<Topic> CreateTopic(Actor actor, long areaId, string name, string? description)
    {
        var area = await access.FindNode<Area>(actor, areaId);

        return await Create(
            actor, area.WorkspaceId, db.Topics.Where(x => x.AreaId == areaId),
            new Topic { Name = name, Description = description, AreaId = areaId });
    }

    public async Task<Subtopic> CreateSubtopic(Actor actor, long topicId, string name, string? description)
    {
        var topic = await access.FindNode<Topic>(actor, topicId);

        return await Create(
            actor, topic.WorkspaceId, db.Subtopics.Where(x => x.TopicId == topicId),
            new Subtopic { Name = name, Description = description, TopicId = topicId });
    }

    /// <summary>RN-04 e RN-06: renomear e mover, só pelo painel e dentro do mesmo workspace.</summary>
    public async Task<TNode> Update<TNode>(Actor actor, long id, string? name, string? description, long? parentId)
        where TNode : Node
    {
        actor.RequirePanel();

        return await db.InTransaction(async () =>
        {
            var node = await access.FindNode<TNode>(actor, id);
            await access.RequireAdmin(actor, node.WorkspaceId);

            if (name is not null)
            {
                node.Name = TextRules.Name(name);
            }

            if (description is not null)
            {
                node.Description = TextRules.Optional(description, TextRules.MaxDescription, "descrição");
            }

            var moved = parentId is { } parent && await MoveTo(actor, node, parent);
            await RequireUniqueName(node);

            audit.Node(actor, node, moved ? "moved" : "updated");
            return node;
        });
    }

    /// <summary>RN-05: só exclui vazio, contando a lixeira. A exclusão é definitiva.</summary>
    public async Task Delete<TNode>(Actor actor, long id) where TNode : Node
    {
        actor.RequirePanel();

        await db.InTransaction(async () =>
        {
            var node = await access.FindNode<TNode>(actor, id);
            await access.RequireAdmin(actor, node.WorkspaceId);

            if (await HasChildren(node))
            {
                throw DomainException.Validation("Só é possível excluir quando está vazio, inclusive sem memórias na lixeira.");
            }

            db.Remove(node);
            audit.Node(actor, node, "deleted");
            return node;
        });
    }

    private async Task<bool> MoveTo(Actor actor, Node node, long parentId)
    {
        switch (node)
        {
            case Topic topic when topic.AreaId != parentId:
                await RequireSameWorkspace<Area>(actor, parentId, node.WorkspaceId);
                topic.AreaId = parentId;
                return true;

            case Subtopic subtopic when subtopic.TopicId != parentId:
                await RequireSameWorkspace<Topic>(actor, parentId, node.WorkspaceId);
                subtopic.TopicId = parentId;
                return true;

            default:
                return false;
        }
    }

    private async Task RequireUniqueName(Node node)
    {
        var name = node.Name;

        var taken = await Siblings(node)
            .AnyAsync(other => other.Id != node.Id && MemoDb.NameKey(other.Name) == MemoDb.NameKey(name));

        if (taken) throw DomainException.Duplicate("Já existe um item com esse nome no mesmo lugar.");
    }

    private IQueryable<Node> Siblings(Node node) => node switch
    {
        Topic topic => db.Topics.Where(x => x.AreaId == topic.AreaId),
        Subtopic subtopic => db.Subtopics.Where(x => x.TopicId == subtopic.TopicId),
        _ => db.Areas.Where(x => x.WorkspaceId == node.WorkspaceId),
    };

    private Task<bool> HasChildren(Node node) => node switch
    {
        Area => db.Topics.AnyAsync(x => x.AreaId == node.Id),
        Topic => db.Subtopics.AnyAsync(x => x.TopicId == node.Id),
        _ => db.Memories.AnyAsync(x => x.SubtopicId == node.Id),
    };

    private async Task RequireSameWorkspace<TNode>(Actor actor, long id, long workspaceId) where TNode : Node
    {
        var node = await access.FindNode<TNode>(actor, id);
        if (node.WorkspaceId == workspaceId) return;

        throw DomainException.Validation("Só é possível mover dentro do mesmo workspace.");
    }

    private async Task<TNode> Create<TNode>(Actor actor, long workspaceId, IQueryable<TNode> siblings, TNode node)
        where TNode : Node
    {
        actor.Require(Permissions.Write);
        await access.RoleIn(actor, workspaceId);

        node.Name = TextRules.Name(node.Name);
        node.Description = TextRules.Optional(node.Description, TextRules.MaxDescription, "descrição");

        return await db.InTransaction(() => FindOrAdd(actor, workspaceId, siblings, node, []));
    }

    /// <summary>Devolve o irmão de mesmo nome, se houver; senão grava o novo.</summary>
    private async Task<TNode> FindOrAdd<TNode>(
        Actor actor,
        long workspaceId,
        IQueryable<TNode> siblings,
        TNode node,
        List<string> created) where TNode : Node
    {
        var name = node.Name;
        var existing = await siblings.FirstOrDefaultAsync(x => MemoDb.NameKey(x.Name) == MemoDb.NameKey(name));
        if (existing is not null) return existing;

        node.Id = 0; // a transação pode ter sido repetida
        node.WorkspaceId = workspaceId;
        node.CreatedBy = actor.UserId;
        node.CreatedAt = time.GetUtcNow();

        db.Add(node);
        await db.SaveChangesAsync();

        audit.Node(actor, node, "created");
        created.Add(node.GetType().Name.ToLowerInvariant());
        return node;
    }
}
