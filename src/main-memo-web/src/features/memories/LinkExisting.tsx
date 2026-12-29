import { useFetcher, useParams } from "react-router";
import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import type { SearchResult } from "../../types/memory";

export function LinkExisting({ id }: { id: number }) {
  const { workspaceId } = useParams();
  const search = useFetcher<SearchResult>();
  const candidates = search.data?.results.filter((hit) => hit.id !== id) ?? [];

  return (
    <>
      <h3>Ligar uma memória existente</h3>
      <search.Form method="get" action={`/workspaces/${workspaceId}/busca`} className="row">
        <input
          name="q"
          type="search"
          placeholder="Buscar"
          aria-label="Buscar para ligar"
          required
        />
        <button>Buscar</button>
      </search.Form>
      {candidates.map((hit) => (
        <ActionForm key={hit.id} className="row">
          <span className="text">
            #{hit.id} {hit.content}
          </span>
          <HiddenFields values={{ target: hit.id, intent: "link" }} />
          <button name="kind" value="part">
            Como parte
          </button>
          <button name="kind" value="continuation">
            Como continuação
          </button>
        </ActionForm>
      ))}
    </>
  );
}
