import { Link, useParams } from "react-router";
import type { Preview } from "../../types/memory";
import { UnlinkButton } from "./UnlinkButton";

/** Quem agrega ou antecede a memória aberta. */
export function ParentMemories({
  title,
  items,
  target,
}: {
  title: string;
  items: Preview[];
  target: number;
}) {
  const { workspaceId } = useParams();
  if (items.length === 0) return null;

  return (
    <>
      <h3>{title}</h3>
      {items.map((parent) => (
        <div key={parent.id} className="row">
          <Link to={`/workspaces/${workspaceId}/memorias/${parent.id}`}>
            #{parent.id} {parent.content}
          </Link>
          <UnlinkButton source={parent.id} target={target} />
        </div>
      ))}
    </>
  );
}
