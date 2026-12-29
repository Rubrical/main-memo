import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";

export function UnlinkButton({ source, target }: { source: number; target: number }) {
  return (
    <ActionForm>
      <HiddenFields values={{ source, target }} />
      <button name="intent" value="unlink">
        Desligar
      </button>
    </ActionForm>
  );
}
