import { Link } from "react-router";
import { send } from "../../api/client";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";
import { AuthCard } from "./AuthCard";
import { linkParams } from "./linkParams";

export const confirmEmailAction = action((_, { request }) =>
  send("POST", "/auth/confirm-email", linkParams(request.url)),
);

/** A confirmação exige um clique, para leitores de e-mail que abrem links não a gastarem. */
export function ConfirmEmailPage() {
  return (
    <AuthCard title="Confirmar novo e-mail">
      <ActionForm className="stack" success="E-mail confirmado. Use-o para entrar.">
        <button>Confirmar</button>
      </ActionForm>
      <p>
        <Link to="/entrar">Ir para a entrada</Link>
      </p>
    </AuthCard>
  );
}
