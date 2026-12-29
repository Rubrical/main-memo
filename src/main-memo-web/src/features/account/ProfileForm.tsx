import { useMe } from "../../layout/useMe";
import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";

export function ProfileForm() {
  const me = useMe();

  return (
    <ActionForm className="card stack" success="Perfil salvo.">
      <h3>Perfil</h3>
      <HiddenFields values={{ intent: "profile" }} />
      <label>
        Nome
        <input name="displayName" defaultValue={me.displayName} maxLength={60} required />
      </label>
      <label>
        Fuso horário (usado nos lembretes)
        <input name="timeZone" defaultValue={me.timeZone} required />
      </label>
      <button>Salvar</button>
    </ActionForm>
  );
}
