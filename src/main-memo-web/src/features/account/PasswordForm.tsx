import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import { NewPasswordFields } from "../auth/NewPasswordFields";

export function PasswordForm() {
  return (
    <ActionForm className="card stack" success="Senha trocada. As outras sessões foram encerradas.">
      <h3>Senha</h3>
      <HiddenFields values={{ intent: "password" }} />
      <label>
        Senha atual
        <input name="currentPassword" type="password" autoComplete="current-password" required />
      </label>
      <NewPasswordFields />
      <button>Trocar senha</button>
    </ActionForm>
  );
}
