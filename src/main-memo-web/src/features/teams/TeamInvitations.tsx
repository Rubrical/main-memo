import { ActionForm } from "../../shared/ActionForm";
import { formatDateTime } from "../../shared/format";
import { HiddenFields } from "../../shared/HiddenFields";
import type { PendingInvite } from "../../types/team";

export function TeamInvitations({ invitations }: { invitations: PendingInvite[] }) {
  return (
    <>
      <h3>Convidar</h3>
      <p>A pessoa precisa ter uma conta com o mesmo e-mail do convite.</p>
      <ActionForm className="row" key={invitations.length}>
        <HiddenFields values={{ intent: "invite" }} />
        <input name="email" type="email" placeholder="E-mail" aria-label="E-mail" required />
        <select name="role" aria-label="Papel">
          <option value="member">Membro</option>
          <option value="admin">Admin</option>
        </select>
        <button>Enviar convite</button>
      </ActionForm>
      {invitations.map((invite) => (
        <ActionForm key={invite.id} className="row">
          <span>
            {invite.email} · expira em {formatDateTime(invite.expiresAt)}
          </span>
          <HiddenFields values={{ intent: "revoke", invitationId: invite.id }} />
          <button>Revogar</button>
        </ActionForm>
      ))}
    </>
  );
}
