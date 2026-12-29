import { Link, redirect, useLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../../api/client";
import { action } from "../../shared/action";
import type { Me } from "../../types/me";
import type { Team } from "../../types/team";
import { MemberCard } from "./MemberCard";
import { TeamInvitations } from "./TeamInvitations";

export const teamLoader = ({ params }: LoaderFunctionArgs) => api<Team>(`/teams/${params.teamId}`);

export const teamAction = action(async (form, { params }) => {
  const team = `/teams/${params.teamId}`;

  switch (form.intent) {
    case "invite":
      return send("POST", `${team}/invitations`, { email: form.email, role: form.role });

    case "revoke":
      return send("DELETE", `${team}/invitations/${form.invitationId}`);

    case "role":
      return send("PUT", `${team}/members/${form.userId}`, { role: form.role });

    default:
      await send("DELETE", `${team}/members/${form.userId}`);
      return leftTheTeam(Number(form.userId));
  }
});

/** Quem saiu da própria equipe não pode mais ver a página dela. */
async function leftTheTeam(userId: number) {
  const me = await api<Me>("/me");

  return me.id === userId ? redirect("/equipes") : null;
}

export function TeamPage() {
  const team = useLoaderData<typeof teamLoader>();

  return (
    <div className="content">
      <h2>{team.name}</h2>
      <p>
        <Link to={`/workspaces/${team.id}`}>Abrir as memórias da equipe</Link>
      </p>
      {team.members.map((member) => (
        <MemberCard key={member.userId} member={member} canManage={team.myRole === "admin"} />
      ))}
      {team.myRole === "admin" && <TeamInvitations invitations={team.invitations} />}
    </div>
  );
}
