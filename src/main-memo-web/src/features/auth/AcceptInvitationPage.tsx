import { redirect } from "react-router";
import { send } from "../../api/client";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";
import { AuthCard } from "./AuthCard";
import { linkParams } from "./linkParams";
import { NewPasswordFields } from "./NewPasswordFields";
import { requireSamePassword } from "./requireSamePassword";

export const acceptInvitationAction = action(async (form, { request }) => {
  requireSamePassword(form.password, form.confirmation);
  const { userId, token } = linkParams(request.url);
  const { displayName, password } = form;

  await send("POST", "/auth/accept-invitation", { userId, token, displayName, password });
  return redirect("/");
});

export function AcceptInvitationPage() {
  return (
    <AuthCard title="Criar sua conta">
      <ActionForm className="stack">
        <label>
          Seu nome
          <input name="displayName" autoComplete="name" maxLength={60} required />
        </label>
        <NewPasswordFields />
        <button>Criar conta e entrar</button>
      </ActionForm>
    </AuthCard>
  );
}
