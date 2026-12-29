using MainMemo.Core.Data;

namespace MainMemo.Core.Knowledge;

/// <summary>Registro de quem fez o quê, sem conteúdo. É gravado junto com a alteração (RN-26).</summary>
public class AuditTrail(MemoDb db, TimeProvider time)
{
    public void Node(Actor actor, Node node, string action) =>
        Add(actor, node.WorkspaceId, node.GetType().Name.ToLowerInvariant(), node.Id, action);

    /// <param name="actor">Nulo quando é a rotina automática.</param>
    public void Memory(Actor? actor, Memory memory, string action) =>
        Add(actor, memory.WorkspaceId, "memory", memory.Id, action, version: memory.Version);

    public void Link(Actor actor, long workspaceId, long sourceId, long targetId, string action) =>
        Add(actor, workspaceId, "memory", sourceId, action, relatedId: targetId);

    private void Add(
        Actor? actor,
        long workspaceId,
        string entity,
        long entityId,
        string action,
        int? version = null,
        long? relatedId = null)
    {
        db.Events.Add(new AuditEvent
        {
            WorkspaceId = workspaceId,
            Entity = entity,
            EntityId = entityId,
            Action = action,
            Version = version,
            RelatedId = relatedId,
            ActorId = actor?.UserId,
            ClientId = actor?.ClientId,
            CreatedAt = time.GetUtcNow(),
        });
    }
}
