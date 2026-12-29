import { useMe } from "../../layout/useMe";
import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";

export function EmailForm() {
  const me = useMe();

  return (
    <ActionForm className="card stack" success="Enviamos um link de confirmação ao novo endereço.">
      <h3>E-mail</h3>
      <p>Atual: {me.email}</p>
      <HiddenFields values={{ intent: "email" }} />
      <label>
        Novo e-mail
        <input name="newEmail" type="email" required />
      </label>
      <label>
        Senha atual
        <input name="currentPassword" type="password" autoComplete="current-password" required />
      </label>
      <button>Trocar e-mail</button>
    </ActionForm>
  );
}
