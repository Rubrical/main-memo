import type { FormEvent } from "react";
import { useNavigate, useParams } from "react-router";

export function SearchBox() {
  const { workspaceId } = useParams();
  const navigate = useNavigate();

  function search(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const query = new FormData(event.currentTarget).get("q") as string;

    navigate(`/workspaces/${workspaceId}/busca?q=${encodeURIComponent(query)}`);
  }

  return (
    <form onSubmit={search}>
      <input
        name="q"
        type="search"
        placeholder="Buscar memórias"
        aria-label="Buscar memórias"
        required
      />
    </form>
  );
}
