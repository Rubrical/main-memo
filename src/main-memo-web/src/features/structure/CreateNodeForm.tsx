import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import type { Level } from "./Level";

export function CreateNodeForm({
  level,
  parent,
  label,
}: {
  level: Level;
  parent?: number;
  label: string;
}) {
  return (
    <ActionForm className="row">
      <HiddenFields values={{ level, parent: parent ?? "" }} />
      <input name="name" placeholder={label} aria-label={label} maxLength={60} required />
      <button name="intent" value="create">
        Criar
      </button>
    </ActionForm>
  );
}
