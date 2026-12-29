import { Link, useLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../../api/client";
import { action } from "../../shared/action";
import { ActionForm } from "../../shared/ActionForm";
import type { SubtopicPage as Page } from "../../types/memory";
import { MemoryCard } from "./MemoryCard";

export const subtopicLoader = ({ params, request }: LoaderFunctionArgs) => {
  const cursor = new URL(request.url).searchParams.get("cursor");
  const query = cursor ? `?cursor=${cursor}` : "";

  return api<Page>(`/subtopics/${params.subtopicId}/memories${query}`);
};

export const createMemoryAction = action(({ content }, { params }) =>
  send("POST", "/memories", { subtopicId: Number(params.subtopicId), content }),
);

export function SubtopicPage() {
  const { place, memories, nextCursor } = useLoaderData<typeof subtopicLoader>();

  return (
    <>
      <h2>
        {place.area.name} / {place.topic.name} / {place.subtopic.name}
      </h2>
      {memories.map((memory) => (
        <MemoryCard key={memory.id} memory={memory} />
      ))}
      {nextCursor && <Link to={`?cursor=${nextCursor}`}>Próximas</Link>}
      <ActionForm key={memories.length}>
        <textarea
          name="content"
          rows={4}
          placeholder="Nova memória"
          aria-label="Nova memória"
          required
        />
        <button>Gravar</button>
      </ActionForm>
    </>
  );
}
