import { useLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../api";
import type { TrashItem } from "../types";
import { ActionForm, action, when } from "../ui";

export const loader = ({ params }: LoaderFunctionArgs) => api<TrashItem[]>(`/workspaces/${params.workspaceId}/trash`);

export const trashAction = action(({ intent, id }) =>
  intent === "restore" ? send("POST", `/trash/${id}/restore`) : send("DELETE", `/trash/${id}`));

export function TrashPage() {
  const items = useLoaderData<typeof loader>();
  const days = (iso: string) => Math.max(0, Math.ceil((Date.parse(iso) - Date.now()) / 86_400_000));
  return (
    <>
      <h2>Lixeira</h2>
      {items.length === 0 && <p>A lixeira está vazia.</p>}
      {items.map((t) => (
        <div key={t.id} className="card">
          <p className="text">{t.content}</p>
          <small>#{t.id} · excluída por {t.deletedBy} em {when(t.deletedAt)} · {days(t.purgeAt)} dia(s) restantes</small>
          <div className="row">
            <ActionForm><input type="hidden" name="id" value={t.id} /><button name="intent" value="restore">Restaurar</button></ActionForm>
            <ActionForm confirm="Expurgar agora? Não há como desfazer.">
              <input type="hidden" name="id" value={t.id} /><button className="danger" name="intent" value="purge">Expurgar agora</button>
            </ActionForm>
          </div>
        </div>
      ))}
    </>
  );
}
