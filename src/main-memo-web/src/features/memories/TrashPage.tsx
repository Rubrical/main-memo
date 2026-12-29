import { useLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../../api/client";
import { action } from "../../shared/action";
import type { TrashItem } from "../../types/memory";
import { TrashCard } from "./TrashCard";

export const trashLoader = ({ params }: LoaderFunctionArgs) =>
  api<TrashItem[]>(`/workspaces/${params.workspaceId}/trash`);

export const trashAction = action(({ intent, id }) => {
  if (intent === "restore") return send("POST", `/trash/${id}/restore`);

  return send("DELETE", `/trash/${id}`);
});

export function TrashPage() {
  const items = useLoaderData<typeof trashLoader>();

  return (
    <>
      <h2>Lixeira</h2>
      {items.length === 0 && <p>A lixeira está vazia.</p>}
      {items.map((item) => (
        <TrashCard key={item.id} item={item} />
      ))}
    </>
  );
}
