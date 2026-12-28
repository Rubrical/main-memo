import { Link, useLoaderData, useParams, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../api";
import type { SubtopicPage } from "../types";
import { ActionForm, action } from "../ui";

export const loader = ({ params, request }: LoaderFunctionArgs) => {
  const cursor = new URL(request.url).searchParams.get("cursor");
  return api<SubtopicPage>(`/subtopics/${params.subtopicId}/memories${cursor ? `?cursor=${cursor}` : ""}`);
};

export const createAction = action(({ content }, { params }) => send("POST", "/memories", { subtopicId: Number(params.subtopicId), content }));

export function Subtopic() {
  const { place, memories, nextCursor } = useLoaderData<typeof loader>();
  const { workspaceId } = useParams();
  return (
    <>
      <h2>{place.area.name} / {place.topic.name} / {place.subtopic.name}</h2>
      {memories.map((m) => {
        const parts = m.links.filter((l) => l.kind === "part" && l.sourceId === m.id).length;
        const continued = m.links.some((l) => l.kind === "continuation" && l.sourceId === m.id);
        return (
          <Link key={m.id} className="card" to={`/workspaces/${workspaceId}/memorias/${m.id}`}>
            <p className="text">{m.content}</p>
            <small>#{m.id} · v{m.version}{parts > 0 && ` · ${parts} parte(s)`}{continued && " · continua"}{m.external && " · externa"}</small>
          </Link>
        );
      })}
      {nextCursor && <Link to={`?cursor=${nextCursor}`}>Próximas</Link>}
      <ActionForm key={memories.length}>
        <textarea name="content" rows={4} placeholder="Nova memória" aria-label="Nova memória" required />
        <button>Gravar</button>
      </ActionForm>
    </>
  );
}
