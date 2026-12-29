import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";

export function InviteUserForm() {
  return (
    <ActionForm className="row">
      <HiddenFields values={{ intent: "invite" }} />
      <input name="email" type="email" placeholder="E-mail" aria-label="E-mail" required />
      <label>
        <input name="isAdmin" type="checkbox" /> Administrador
      </label>
      <button>Convidar</button>
    </ActionForm>
  );
}
