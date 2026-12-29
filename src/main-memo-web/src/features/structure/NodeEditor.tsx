import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import type { Level, Option } from "./Level";

type Props = {
  level: Level;
  id: number;
  name: string;
  parents?: Option[];
  parentId?: number;
};

export function NodeEditor({ level, id, name, parents, parentId }: Props) {
  return (
    <div className="row">
      <ActionForm className="row">
        <HiddenFields values={{ level, id }} />
        <input
          name="name"
          defaultValue={name}
          key={name}
          maxLength={60}
          required
          aria-label="Nome"
        />
        <button name="intent" value="rename">
          Renomear
        </button>
      </ActionForm>
      {parents && (
        <ActionForm className="row">
          <HiddenFields values={{ level, id }} />
          <select name="parent" defaultValue={parentId} aria-label="Mover para">
            {parents.map((parent) => (
              <option key={parent.id} value={parent.id}>
                {parent.label}
              </option>
            ))}
          </select>
          <button name="intent" value="move">
            Mover
          </button>
        </ActionForm>
      )}
      <ActionForm confirm={`Excluir "${name}" definitivamente?`}>
        <HiddenFields values={{ level, id }} />
        <button className="danger" name="intent" value="delete">
          Excluir
        </button>
      </ActionForm>
    </div>
  );
}
