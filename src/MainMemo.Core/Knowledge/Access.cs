using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Permissão efetiva = papel no workspace ∩ permissões do token. Sem acesso responde not_found.</summary>
public class Access(MemoDb db)
{
    public Task<List<WorkspaceInfo>> Workspaces(Actor actor) =>
        (from m in db.Members
         join w in db.Workspaces on m.WorkspaceId equals w.Id
         where m.UserId == actor.UserId
         orderby w.Kind, w.Id
         select new WorkspaceInfo(w.Id, w.Name, w.Kind, m.Role)).ToListAsync();

    public async Task<long[]> Ids(Actor actor) => await db.Members.Where(m => m.UserId == actor.UserId).Select(m => m.WorkspaceId).ToArrayAsync();

    public async Task<long> Personal(Actor actor) => (await Workspaces(actor)).First(w => w.Kind == "personal").Id;

    public async Task<string> Role(Actor actor, long workspaceId) =>
        await db.Members.Where(m => m.UserId == actor.UserId && m.WorkspaceId == workspaceId).Select(m => m.Role).FirstOrDefaultAsync()
        ?? throw DomainException.NotFound();

    public async Task RequireAdmin(Actor actor, long workspaceId)
    {
        if (await Role(actor, workspaceId) != "admin") throw DomainException.Forbidden("Só um admin do workspace pode fazer isso.");
    }

    /// <summary>Área, tópico ou subtópico visível ao ator.</summary>
    public async Task<T> Node<T>(Actor actor, long id) where T : Node
    {
        var ids = await Ids(actor);
        return await db.Set<T>().FirstOrDefaultAsync(n => n.Id == id && ids.Contains(n.WorkspaceId)) ?? throw DomainException.NotFound();
    }

    /// <summary>Memória visível; com <paramref name="forUpdate"/> a linha fica travada até o fim da transação.</summary>
    public async Task<Memory> Memory(Actor actor, long id, bool deleted = false, bool forUpdate = false)
    {
        var ids = await Ids(actor);
        var rows = forUpdate
            ? await db.Memories.FromSql($"select * from memory where id = {id} for update").ToListAsync()
            : await db.Memories.Where(m => m.Id == id).ToListAsync();
        return rows.FirstOrDefault(m => ids.Contains(m.WorkspaceId) && m.DeletedAt is null != deleted) ?? throw DomainException.NotFound();
    }

    public async Task<Place> Place(long subtopicId) =>
        await (from s in db.Subtopics
               join t in db.Topics on s.TopicId equals t.Id
               join a in db.Areas on t.AreaId equals a.Id
               join w in db.Workspaces on s.WorkspaceId equals w.Id
               where s.Id == subtopicId
               select new Place(new Ref(w.Id, w.Name), new Ref(a.Id, a.Name), new Ref(t.Id, t.Name), new Ref(s.Id, s.Name))).FirstAsync();
}
