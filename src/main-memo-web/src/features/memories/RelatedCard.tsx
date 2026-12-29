import { Link, useParams } from "react-router";
import type { Related } from "../../types/memory";
import { ReorderButton } from "./ReorderButton";
import { UnlinkButton } from "./UnlinkButton";

export function RelatedCard({ item, siblings }: { item: Related; siblings: number[] }) {
  const { workspaceId } = useParams();

  return (
    <div className={`card depth-${item.depth}`}>
      <Link to={`/workspaces/${workspaceId}/memorias/${item.id}`}>#{item.id}</Link>{" "}
      <small>
        {item.kind === "part" ? "parte" : "continuação"} de #{item.fromId}
      </small>
      <p className="text">{item.content}</p>
      <div className="row">
        <ReorderButton ids={siblings} id={item.id} step={-1} label="Subir" />
        <ReorderButton ids={siblings} id={item.id} step={1} label="Descer" />
        <UnlinkButton source={item.fromId} target={item.id} />
      </div>
    </div>
  );
}
