import { send } from "../../api/client";
import { action } from "../../shared/action";
import { AreaEditor } from "./AreaEditor";
import { CreateNodeForm } from "./CreateNodeForm";
import { useWorkspaceIndex } from "./useWorkspaceIndex";

/** Criar, renomear, mover e excluir estrutura (RN-04). */
export const structureAction = action(({ intent, level, id, name, parent }, { params }) => {
  const parentKey = level === "topics" ? "areaId" : "topicId";

  switch (intent) {
    case "create":
      return send("POST", `/${level}`, {
        name,
        workspaceId: Number(params.workspaceId),
        [parentKey]: Number(parent),
      });

    case "rename":
      return send("PATCH", `/${level}/${id}`, { name });

    case "move":
      return send("PATCH", `/${level}/${id}`, { [parentKey]: Number(parent) });

    default:
      return send("DELETE", `/${level}/${id}`);
  }
});

export function StructurePage() {
  const { areas } = useWorkspaceIndex();

  return (
    <>
      <h2>Estrutura</h2>
      <CreateNodeForm level="areas" label="Nova área" />
      {areas.map((area) => (
        <AreaEditor key={area.id} area={area} />
      ))}
    </>
  );
}
