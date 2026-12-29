import type { Related } from "../../types/memory";
import { RelatedCard } from "./RelatedCard";

export function RelatedMemories({ id, related }: { id: number; related: Related[] }) {
  if (related.length === 0) return null;

  const partIds = related
    .filter((item) => item.fromId === id && item.kind === "part")
    .map((item) => item.id);

  return (
    <>
      <h3>Partes e continuações</h3>
      {related.map((item) => (
        <RelatedCard key={item.id} item={item} siblings={item.fromId === id ? partIds : []} />
      ))}
    </>
  );
}
