import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import type { MemoryDetails } from "../../types/memory";
import { useWorkspaceIndex } from "../structure/useWorkspaceIndex";

export function MoveOrDelete({
  memory,
  subtopicId,
}: {
  memory: MemoryDetails;
  subtopicId: number;
}) {
  const { areas } = useWorkspaceIndex();
  const places = areas.flatMap((area) =>
    area.topics.flatMap((topic) =>
      topic.subtopics.map((subtopic) => ({
        id: subtopic.id,
        label: `${area.name} / ${topic.name} / ${subtopic.name}`,
      })),
    ),
  );

  return (
    <>
      <h3>Mover ou excluir</h3>
      <ActionForm className="row">
        <select name="subtopic" defaultValue={subtopicId} key={subtopicId} aria-label="Subtópico">
          {places.map((place) => (
            <option key={place.id} value={place.id}>
              {place.label}
            </option>
          ))}
        </select>
        <button name="intent" value="move">
          Mover
        </button>
      </ActionForm>
      <ActionForm confirm="Mover para a lixeira?">
        <HiddenFields values={{ version: memory.version, subtopic: subtopicId }} />
        <button className="danger" name="intent" value="delete">
          Excluir
        </button>
      </ActionForm>
    </>
  );
}
