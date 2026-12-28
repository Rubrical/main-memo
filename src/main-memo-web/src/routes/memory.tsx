import { useEffect, useState } from "react";
import { Link, redirect, useFetcher, useLoaderData, useParams, useRouteLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../api";
import type { Index, Memory, Preview, Search } from "../types";
import { ActionForm, action, when, type Result } from "../ui";

export const loader = ({ params }: LoaderFunctionArgs) => api<Memory>(`/memories/${params.memoryId}?depth=2`);

export const memoryAction = action(async (form, { params }) => {
  const id = Number(params.memoryId), version = Number(form.version);
  const source = Number(form.source ?? id), target = Number(form.target);
  switch (form.intent) {
    case "save":
      return send("PUT", `/memories/${id}`, { expectedVersion: version, content: form.content, external: form.external === "on" });
    case "link":
      return send("PUT", `/memories/${source}/links/${target}`, { kind: form.kind });
    case "unlink":
      return send("DELETE", `/memories/${source}/links/${target}`);
    case "order":
      for (const [index, part] of form.order.split(",").entries())
        await send("PUT", `/memories/${id}/links/${part}`, { kind: "part", position: index + 1 });
      return null;
    case "move":
      return send("POST", `/memories/${id}/move`, { subtopicId: Number(form.subtopic) });
    default:
      await send("DELETE", `/memories/${id}?expectedVersion=${version}`);
      return redirect(`/workspaces/${params.workspaceId}/subtopicos/${form.subtopic}`);
  }
});

/** O texto digitado fica no estado e sobrevive a um version_conflict. */
function Editor({ memory }: { memory: Memory["memory"] }) {
  const fetcher = useFetcher<Result>();
  const [text, setText] = useState(memory.content);
  const [external, setExternal] = useState(memory.external);
  const [base, setBase] = useState(memory.version);
  const conflict = fetcher.data?.conflict as { version: number; content: string } | undefined;
  const saved = (fetcher.data?.data as { version?: number } | undefined)?.version;
  useEffect(() => { if (conflict) setBase(conflict.version); }, [conflict]);
  useEffect(() => { if (saved) setBase(saved); }, [saved]);
  return (
    <fetcher.Form method="post">
      <input type="hidden" name="version" value={base} />
      {conflict && <p className="error" role="alert">Outra pessoa ou agente gravou a versão {conflict.version}. Compare, ajuste o seu texto e salve de novo.</p>}
      <div className={conflict ? "compare" : undefined}>
        <label>Seu texto<textarea name="content" rows={10} value={text} onChange={(e) => setText(e.target.value)} required /></label>
        {conflict && <label>Versão atual<textarea rows={10} value={conflict.content} readOnly /></label>}
      </div>
      <label className="row"><input type="checkbox" name="external" checked={external} onChange={(e) => setExternal(e.target.checked)} /> Conteúdo externo (RN-13)</label>
      <button name="intent" value="save">Salvar</button>
      {!conflict && fetcher.data?.error && <p className="error" role="alert">{fetcher.data.error}</p>}
    </fetcher.Form>
  );
}

function Unlink({ source, target }: { source: number; target: number }) {
  return (
    <ActionForm>
      <input type="hidden" name="source" value={source} /><input type="hidden" name="target" value={target} />
      <button name="intent" value="unlink">Desligar</button>
    </ActionForm>
  );
}

function Parents({ title, items, target }: { title: string; items: Preview[]; target: number }) {
  const { workspaceId } = useParams();
  if (items.length === 0) return null;
  return (
    <>
      <h3>{title}</h3>
      {items.map((p) => <div key={p.id} className="row"><Link to={`/workspaces/${workspaceId}/memorias/${p.id}`}>#{p.id} {p.content}</Link><Unlink source={p.id} target={target} /></div>)}
    </>
  );
}

function LinkExisting({ id }: { id: number }) {
  const { workspaceId } = useParams();
  const search = useFetcher<Search>();
  return (
    <>
      <h3>Ligar uma memória existente</h3>
      <search.Form method="get" action={`/workspaces/${workspaceId}/busca`} className="row">
        <input name="q" type="search" placeholder="Buscar" aria-label="Buscar para ligar" required />
        <button>Buscar</button>
      </search.Form>
      {search.data?.results.filter((r) => r.id !== id).map((r) => (
        <ActionForm key={r.id} className="row">
          <span className="text">#{r.id} {r.content}</span>
          <input type="hidden" name="target" value={r.id} /><input type="hidden" name="intent" value="link" />
          <button name="kind" value="part">Como parte</button>
          <button name="kind" value="continuation">Como continuação</button>
        </ActionForm>
      ))}
    </>
  );
}

export function MemoryPage() {
  const { memory, place, related, partOf, continues, truncated } = useLoaderData<typeof loader>();
  const { areas } = useRouteLoaderData("workspace") as Index;
  const base = `/workspaces/${useParams().workspaceId}`;
  const parts = related.filter((r) => r.fromId === memory.id && r.kind === "part").map((r) => r.id);
  const moved = (i: number, by: number) => {
    const order = [...parts];
    [order[i], order[i + by]] = [order[i + by], order[i]];
    return order.join(",");
  };
  return (
    <>
      <h2><Link to={`${base}/subtopicos/${place.subtopic.id}`}>{place.subtopic.name}</Link> / #{memory.id}</h2>
      <p><small>v{memory.version} · {memory.updatedBy}{memory.updatedVia && ` via ${memory.updatedVia}`} · {when(memory.updatedAt)} · <Link to="historico">Histórico</Link></small></p>
      <Editor key={memory.id} memory={memory} />

      <Parents title="Continua" items={continues ? [continues] : []} target={memory.id} />
      <Parents title="Agregada por" items={partOf} target={memory.id} />
      {related.length > 0 && <h3>Partes e continuações</h3>}
      {related.map((r) => {
        const i = r.fromId === memory.id ? parts.indexOf(r.id) : -1;
        return (
          <div key={r.id} className={`card depth-${r.depth}`}>
            <Link to={`${base}/memorias/${r.id}`}>#{r.id}</Link> <small>{r.kind === "part" ? "parte" : "continuação"} de #{r.fromId}</small>
            <p className="text">{r.content}</p>
            <div className="row">
              {[-1, 1].map((by) => i >= 0 && parts[i + by] !== undefined && (
                <ActionForm key={by}>
                  <input type="hidden" name="order" value={moved(i, by)} />
                  <button name="intent" value="order">{by < 0 ? "Subir" : "Descer"}</button>
                </ActionForm>
              ))}
              <Unlink source={r.fromId} target={r.id} />
            </div>
          </div>
        );
      })}
      {truncated && <p>Há mais memórias ligadas do que cabe aqui.</p>}
      <LinkExisting key={memory.id} id={memory.id} />

      <h3>Mover ou excluir</h3>
      <ActionForm className="row">
        <select name="subtopic" defaultValue={place.subtopic.id} key={place.subtopic.id} aria-label="Subtópico">
          {areas.flatMap((a) => a.topics.flatMap((t) => t.subtopics.map((s) => <option key={s.id} value={s.id}>{a.name} / {t.name} / {s.name}</option>)))}
        </select>
        <button name="intent" value="move">Mover</button>
      </ActionForm>
      <ActionForm confirm="Mover para a lixeira?">
        <input type="hidden" name="version" value={memory.version} /><input type="hidden" name="subtopic" value={place.subtopic.id} />
        <button className="danger" name="intent" value="delete">Excluir</button>
      </ActionForm>
    </>
  );
}
