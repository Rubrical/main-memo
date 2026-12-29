import { redirect } from "react-router";
import { send } from "../../api/client";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";
import { AuthCard } from "./AuthCard";
import { linkParams } from "./linkParams";
import { NewPasswordFields } from "./NewPasswordFields";
import { requireSamePassword } from "./requireSamePassword";

export const resetPasswordAction = action(async ({ password, confirmation }, { request }) => {
  requireSamePassword(password, confirmation);
  const { userId, token } = linkParams(request.url);

  await send("POST", "/auth/reset-password", { userId, token, password });
  return redirect("/entrar");
});

export function ResetPasswordPage() {
  return (
    <AuthCard title="Escolher nova senha">
      <ActionForm className="stack">
        <NewPasswordFields />
        <button>Salvar senha</button>
      </ActionForm>
    </AuthCard>
  );
}
