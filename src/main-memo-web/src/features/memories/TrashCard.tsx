import { ActionForm } from "../../shared/ActionForm";
import { daysUntil, formatDateTime } from "../../shared/format";
import { HiddenFields } from "../../shared/HiddenFields";
import type { TrashItem } from "../../types/memory";

export function TrashCard({ item }: { item: TrashItem }) {
  return (
    <div className="card">
      <p className="text">{item.content}</p>
      <small>
        #{item.id} · excluída por {item.deletedBy} em {formatDateTime(item.deletedAt)} ·{" "}
        {daysUntil(item.purgeAt)} dia(s) restantes
      </small>
      <div className="row">
        <ActionForm>
          <HiddenFields values={{ id: item.id }} />
          <button name="intent" value="restore">
            Restaurar
          </button>
        </ActionForm>
        <ActionForm confirm="Expurgar agora? Não há como desfazer.">
          <HiddenFields values={{ id: item.id }} />
          <button className="danger" name="intent" value="purge">
            Expurgar agora
          </button>
        </ActionForm>
      </div>
    </div>
  );
}
