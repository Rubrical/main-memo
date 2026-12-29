import { Link, useLoaderData, useParams, type LoaderFunctionArgs } from "react-router";
import { api } from "../../api/client";
import type { SearchResult } from "../../types/memory";

export const searchLoader = ({ params, request }: LoaderFunctionArgs) => {
  const query = new URL(request.url).searchParams.get("q") ?? "";

  return api<SearchResult>(
    `/workspaces/${params.workspaceId}/search?q=${encodeURIComponent(query)}`,
  );
};

export function SearchPage() {
  const { results } = useLoaderData<typeof searchLoader>();
  const { workspaceId } = useParams();

  return (
    <>
      <h2>Busca</h2>
      {results.length === 0 && <p>Nada encontrado. Tente um sinônimo.</p>}
      {results.map((hit) => (
        <Link key={hit.id} className="card" to={`/workspaces/${workspaceId}/memorias/${hit.id}`}>
          <p className="text">{hit.content}</p>
          <small>
            {hit.area} / {hit.topic} / {hit.subtopic}
          </small>
        </Link>
      ))}
    </>
  );
}
