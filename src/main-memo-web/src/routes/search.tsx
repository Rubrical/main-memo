import { Link, useLoaderData, useParams, type LoaderFunctionArgs } from "react-router";
import { api } from "../api";
import type { Search } from "../types";

export const loader = ({ params, request }: LoaderFunctionArgs) => {
  const q = new URL(request.url).searchParams.get("q") ?? "";
  return api<Search>(`/workspaces/${params.workspaceId}/search?q=${encodeURIComponent(q)}`);
};

export function SearchPage() {
  const { results } = useLoaderData<typeof loader>();
  const { workspaceId } = useParams();
  return (
    <>
      <h2>Busca</h2>
      {results.length === 0 && <p>Nada encontrado. Tente um sinônimo.</p>}
      {results.map((r) => (
        <Link key={r.id} className="card" to={`/workspaces/${workspaceId}/memorias/${r.id}`}>
          <p className="text">{r.content}</p>
          <small>{r.area} / {r.topic} / {r.subtopic}</small>
        </Link>
      ))}
    </>
  );
}
