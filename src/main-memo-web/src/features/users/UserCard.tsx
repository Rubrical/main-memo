import { useMe } from "../../layout/useMe";
import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import type { User } from "../../types/user";

export function UserCard({ user }: { user: User }) {
  const me = useMe();

  return (
    <div className="card">
      <strong>{user.displayName}</strong> <small>{user.email}</small>
      <p>
        <small>
          {user.isAdmin ? "administrador" : "usuário"}
          {user.pending && " · convite pendente"}
          {user.disabled && " · desativado"}
        </small>
      </p>
      {user.id !== me.id && (
        <ActionForm className="row">
          <HiddenFields values={{ id: user.id }} />
          {user.pending && (
            <button name="intent" value="resend">
              Reenviar convite
            </button>
          )}
          <button name="intent" value={user.isAdmin ? "demote" : "promote"}>
            {user.isAdmin ? "Tirar administração" : "Tornar administrador"}
          </button>
          <button name="intent" value={user.disabled ? "enable" : "disable"}>
            {user.disabled ? "Reativar" : "Desativar"}
          </button>
        </ActionForm>
      )}
    </div>
  );
}
