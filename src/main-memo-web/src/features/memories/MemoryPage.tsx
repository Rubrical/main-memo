import { Link, useLoaderData, useParams, type LoaderFunctionArgs } from "react-router";
import { api } from "../../api/client";
import { formatDateTime } from "../../shared/format";
import type { ReadResult } from "../../types/memory";
import { LinkExisting } from "./LinkExisting";
import { MemoryEditor } from "./MemoryEditor";
import { MoveOrDelete } from "./MoveOrDelete";
import { ParentMemories } from "./ParentMemories";
import { RelatedMemories } from "./RelatedMemories";

export const memoryLoader = ({ params }: LoaderFunctionArgs) =>
  api<ReadResult>(`/memories/${params.memoryId}?depth=2`);

export function MemoryPage() {
  const { memory, place, related, partOf, continues, truncated } =
    useLoaderData<typeof memoryLoader>();
  const { workspaceId } = useParams();

  return (
    <>
      <h2>
        <Link to={`/workspaces/${workspaceId}/subtopicos/${place.subtopic.id}`}>
          {place.subtopic.name}
        </Link>{" "}
        / #{memory.id}
      </h2>
      <p>
        <small>
          v{memory.version} · {memory.updatedBy}
          {memory.updatedVia && ` via ${memory.updatedVia}`} · {formatDateTime(memory.updatedAt)} ·{" "}
          <Link to="historico">Histórico</Link>
        </small>
      </p>
      <MemoryEditor key={memory.id} memory={memory} />

      <ParentMemories title="Continua" items={continues ? [continues] : []} target={memory.id} />
      <ParentMemories title="Agregada por" items={partOf} target={memory.id} />
      <RelatedMemories id={memory.id} related={related} />
      {truncated && <p>Há mais memórias ligadas do que cabe aqui.</p>}

      <LinkExisting key={`link-${memory.id}`} id={memory.id} />
      <MoveOrDelete memory={memory} subtopicId={place.subtopic.id} />
    </>
  );
}
