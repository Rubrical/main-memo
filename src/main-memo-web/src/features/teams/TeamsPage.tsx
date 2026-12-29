import { Link, redirect } from "react-router";
import { send } from "../../api/client";
import { useMe } from "../../layout/useMe";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";

export const teamsAction = action(async ({ name }) => {
  const team = await send<{ id: number }>("POST", "/teams", { name });

  return redirect(`/equipes/${team.id}`);
});

export function TeamsPage() {
  const teams = useMe().workspaces.filter((workspace) => workspace.kind === "team");

  return (
    <div className="content">
      <h2>Equipes</h2>
      {teams.length === 0 && <p>Você ainda não participa de nenhuma equipe.</p>}
      {teams.map((team) => (
        <Link key={team.id} className="card" to={`/equipes/${team.id}`}>
          {team.name} <small>{team.role === "admin" ? "admin" : "membro"}</small>
        </Link>
      ))}
      <ActionForm className="row">
        <input
          name="name"
          placeholder="Nova equipe"
          aria-label="Nome da equipe"
          maxLength={60}
          required
        />
        <button>Criar equipe</button>
      </ActionForm>
    </div>
  );
}
