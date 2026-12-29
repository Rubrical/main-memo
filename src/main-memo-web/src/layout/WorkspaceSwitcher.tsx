import { useNavigate, useParams } from "react-router";
import { useMe } from "./useMe";

export function WorkspaceSwitcher() {
  const { workspaces } = useMe();
  const { workspaceId } = useParams();
  const navigate = useNavigate();

  return (
    <select
      aria-label="Workspace"
      value={workspaceId ?? ""}
      onChange={(event) => navigate(`/workspaces/${event.target.value}`)}
    >
      {!workspaceId && <option value="">Ir para…</option>}
      {workspaces.map((workspace) => (
        <option key={workspace.id} value={workspace.id}>
          {workspace.name}
        </option>
      ))}
    </select>
  );
}
