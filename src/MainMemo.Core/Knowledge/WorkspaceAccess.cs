using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>
/// Autorização sobre o conhecimento. A permissão efetiva é o papel no workspace junto com as permissões do
/// token. Quem não tem acesso recebe not_found, para não revelar que o item existe.
/// </summary>
public class WorkspaceAccess(MemoDb db)
{
    public Task<List<WorkspaceInfo>> ListWorkspaces(Actor actor)
    {
        var query =
            from member in db.Members
            join workspace in db.Workspaces on member.WorkspaceId equals workspace.Id
            where member.UserId == actor.UserId
            orderby workspace.Kind, workspace.Id
            select new WorkspaceInfo(workspace.Id, workspace.Name, workspace.Kind, member.Role);

        return query.ToListAsync();
    }

    public Task<long[]> WorkspaceIds(Actor actor) =>
        db.Members
            .Where(member => member.UserId == actor.UserId)
            .Select(member => member.WorkspaceId)
            .ToArrayAsync();

    public async Task<long> PersonalWorkspaceId(Actor actor)
    {
        var workspaces = await ListWorkspaces(actor);
        return workspaces.First(workspace => workspace.Kind == WorkspaceKind.Personal).Id;
    }

    public async Task<string> RoleIn(Actor actor, long workspaceId)
    {
        var role = await db.Members
            .Where(member => member.UserId == actor.UserId && member.WorkspaceId == workspaceId)
            .Select(member => member.Role)
            .FirstOrDefaultAsync();

        return role ?? throw DomainException.NotFound();
    }

    public async Task RequireAdmin(Actor actor, long workspaceId)
    {
        if (await RoleIn(actor, workspaceId) == WorkspaceRole.Admin) return;

        throw DomainException.Forbidden("Só um admin do workspace pode fazer isso.");
    }

    /// <summary>Área, tópico ou subtópico visível ao ator.</summary>
    public async Task<TNode> FindNode<TNode>(Actor actor, long id) where TNode : Node
    {
        var workspaces = await WorkspaceIds(actor);

        var node = await db.Set<TNode>()
            .FirstOrDefaultAsync(node => node.Id == id && workspaces.Contains(node.WorkspaceId));

        return node ?? throw DomainException.NotFound();
    }

    /// <summary>Memória ativa e visível ao ator.</summary>
    public async Task<Memory> FindMemory(Actor actor, long id)
    {
        var rows = await db.Memories.Where(memory => memory.Id == id).ToListAsync();
        return await Visible(actor, rows, inTrash: false);
    }

    /// <summary>Como <see cref="FindMemory"/>, travando a linha até o fim da transação.</summary>
    public async Task<Memory> LockMemory(Actor actor, long id, bool inTrash = false)
    {
        var rows = await db.Memories.FromSql($"select * from memory where id = {id} for update").ToListAsync();
        return await Visible(actor, rows, inTrash);
    }

    public Task<Place> PlaceOf(long subtopicId)
    {
        var query =
            from subtopic in db.Subtopics
            join topic in db.Topics on subtopic.TopicId equals topic.Id
            join area in db.Areas on topic.AreaId equals area.Id
            join workspace in db.Workspaces on subtopic.WorkspaceId equals workspace.Id
            where subtopic.Id == subtopicId
            select new Place(
                new Ref(workspace.Id, workspace.Name),
                new Ref(area.Id, area.Name),
                new Ref(topic.Id, topic.Name),
                new Ref(subtopic.Id, subtopic.Name));

        return query.FirstAsync();
    }

    private async Task<Memory> Visible(Actor actor, List<Memory> rows, bool inTrash)
    {
        var workspaces = await WorkspaceIds(actor);

        var memory = rows.FirstOrDefault(memory =>
            workspaces.Contains(memory.WorkspaceId) && (memory.DeletedAt is not null) == inTrash);

        return memory ?? throw DomainException.NotFound();
    }
}
