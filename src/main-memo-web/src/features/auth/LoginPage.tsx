import { Link, redirect } from "react-router";
import { send } from "../../api/client";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";
import { AuthCard } from "./AuthCard";

export const loginAction = action(async ({ email, password }, { request }) => {
  await send("POST", "/auth/login", { email, password });

  return redirect(returnPath(request.url));
});

/** Só volta para caminhos do próprio painel. */
function returnPath(url: string) {
  const path = new URL(url).searchParams.get("volta") ?? "/";

  return path.startsWith("/") && !path.startsWith("//") ? path : "/";
}

export function LoginPage() {
  return (
    <AuthCard title="Entrar">
      <ActionForm className="stack">
        <label>
          E-mail
          <input name="email" type="email" autoComplete="username" required />
        </label>
        <label>
          Senha
          <input name="password" type="password" autoComplete="current-password" required />
        </label>
        <button>Entrar</button>
      </ActionForm>
      <p>
        <Link to="/esqueci-senha">Esqueci a senha</Link>
      </p>
    </AuthCard>
  );
}
