import { redirect } from "react-router";
import { send } from "../../api/client";
import { action } from "../../shared/action";

/** Tudo o que se faz na tela de uma memória. */
export const memoryAction = action(async (form, { params }) => {
  const id = Number(params.memoryId);
  const version = Number(form.version);
  const link = `/memories/${form.source ?? id}/links/${form.target}`;

  switch (form.intent) {
    case "save":
      return send("PUT", `/memories/${id}`, {
        expectedVersion: version,
        content: form.content,
        external: form.external === "on",
      });

    case "link":
      return send("PUT", link, { kind: form.kind });

    case "unlink":
      return send("DELETE", link);

    case "order":
      return reorderParts(id, form.order.split(","));

    case "move":
      return send("POST", `/memories/${id}/move`, { subtopicId: Number(form.subtopic) });

    default:
      await send("DELETE", `/memories/${id}?expectedVersion=${version}`);
      return redirect(`/workspaces/${params.workspaceId}/subtopicos/${form.subtopic}`);
  }
});

async function reorderParts(id: number, partIds: string[]) {
  for (const [index, partId] of partIds.entries()) {
    await send("PUT", `/memories/${id}/links/${partId}`, { kind: "part", position: index + 1 });
  }
}
