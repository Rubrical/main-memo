import { Link } from "react-router";
import { send } from "../../api/client";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";
import { AuthCard } from "./AuthCard";

export const forgotPasswordAction = action(({ email }) =>
  send("POST", "/auth/forgot-password", { email }),
);

export function ForgotPasswordPage() {
  return (
    <AuthCard title="Redefinir a senha">
      <ActionForm
        className="stack"
        success="Se houver uma conta com esse e-mail, o link chega em instantes."
      >
        <label>
          E-mail
          <input name="email" type="email" autoComplete="username" required />
        </label>
        <button>Enviar link</button>
      </ActionForm>
      <p>
        <Link to="/entrar">Voltar</Link>
      </p>
    </AuthCard>
  );
}
