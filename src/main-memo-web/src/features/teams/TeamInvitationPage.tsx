import { redirect } from "react-router";
import { send } from "../../api/client";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";
import { linkParams } from "../auth/linkParams";

export const teamInvitationAction = action(async (_, { request }) => {
  const { token } = linkParams(request.url);
  const joined = await send<{ workspaceId: number }>("POST", "/team-invitations/accept", { token });

  return redirect(`/workspaces/${joined.workspaceId}`);
});

export function TeamInvitationPage() {
  return (
    <div className="content">
      <h2>Convite para uma equipe</h2>
      <ActionForm>
        <button>Entrar na equipe</button>
      </ActionForm>
    </div>
  );
}
