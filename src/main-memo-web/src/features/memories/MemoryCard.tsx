import { Link, useParams } from "react-router";
import type { ListedMemory } from "../../types/memory";

export function MemoryCard({ memory }: { memory: ListedMemory }) {
  const { workspaceId } = useParams();
  const outgoing = memory.links.filter((link) => link.sourceId === memory.id);
  const parts = outgoing.filter((link) => link.kind === "part").length;
  const continued = outgoing.some((link) => link.kind === "continuation");

  return (
    <Link className="card" to={`/workspaces/${workspaceId}/memorias/${memory.id}`}>
      <p className="text">{memory.content}</p>
      <small>
        #{memory.id} · v{memory.version}
        {parts > 0 && ` · ${parts} parte(s)`}
        {continued && " · continua"}
        {memory.external && " · externa"}
      </small>
    </Link>
  );
}
