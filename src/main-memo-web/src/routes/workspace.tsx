import { Link, NavLink, Outlet, useLoaderData, useNavigate, useParams, useRouteLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../api";
import type { Index } from "../types";
import { ActionForm, action } from "../ui";

export const loader = ({ params }: LoaderFunctionArgs) => api<Index>(`/workspaces/${params.workspaceId}/index`);

/** Criar, renomear, mover e excluir estrutura (RN-04). */
export const structureAction = action(({ intent, level, id, name, parent }, { params }) => {
  const parentKey = level === "topics" ? "areaId" : "topicId";
  if (intent === "create")
    return send("POST", `/${level}`, { name, workspaceId: Number(params.workspaceId), areaId: Number(parent), topicId: Number(parent) });
  if (intent === "rename") return send("PATCH", `/${level}/${id}`, { name });
  if (intent === "move") return send("PATCH", `/${level}/${id}`, { [parentKey]: Number(parent) });
  return send("DELETE", `/${level}/${id}`);
});

export function Layout() {
  const { areas } = useLoaderData<typeof loader>();
  const { workspaceId } = useParams();
  const navigate = useNavigate();
  const base = `/workspaces/${workspaceId}`;
  return (
    <div className="columns">
      <aside>
        <form onSubmit={(e) => { e.preventDefault(); navigate(`${base}/busca?q=${encodeURIComponent(new FormData(e.currentTarget).get("q") as string)}`); }}>
          <input name="q" type="search" placeholder="Buscar memórias" aria-label="Buscar memórias" required />
        </form>
        <p><Link to={base}>Estrutura</Link> · <Link to={`${base}/lixeira`}>Lixeira</Link></p>
        {areas.map((area) => (
          <section key={area.id}>
            <h3>{area.name}</h3>
            {area.topics.map((topic) => (
              <div key={topic.id}>
                <h4>{topic.name}</h4>
                <ul>
                  {topic.subtopics.map((s) => <li key={s.id}><NavLink to={`${base}/subtopicos/${s.id}`}>{s.name}</NavLink> <small>{s.memories}</small></li>)}
                </ul>
              </div>
            ))}
          </section>
        ))}
      </aside>
      <section className="content"><Outlet /></section>
    </div>
  );
}

type Option = { id: number; label: string };

function Item({ level, id, name, parents, parentId }: { level: string; id: number; name: string; parents?: Option[]; parentId?: number }) {
  return (
    <div className="row">
      <ActionForm className="row">
        <input type="hidden" name="level" value={level} /><input type="hidden" name="id" value={id} />
        <input name="name" defaultValue={name} key={name} maxLength={60} required aria-label="Nome" />
        <button name="intent" value="rename">Renomear</button>
      </ActionForm>
      {parents && (
        <ActionForm className="row">
          <input type="hidden" name="level" value={level} /><input type="hidden" name="id" value={id} />
          <select name="parent" defaultValue={parentId} aria-label="Mover para">{parents.map((p) => <option key={p.id} value={p.id}>{p.label}</option>)}</select>
          <button name="intent" value="move">Mover</button>
        </ActionForm>
      )}
      <ActionForm confirm={`Excluir "${name}" definitivamente?`}>
        <input type="hidden" name="level" value={level} /><input type="hidden" name="id" value={id} />
        <button className="danger" name="intent" value="delete">Excluir</button>
      </ActionForm>
    </div>
  );
}

function Create({ level, parent, label }: { level: string; parent?: number; label: string }) {
  return (
    <ActionForm className="row">
      <input type="hidden" name="level" value={level} /><input type="hidden" name="parent" value={parent ?? ""} />
      <input name="name" placeholder={label} aria-label={label} maxLength={60} required />
      <button name="intent" value="create">Criar</button>
    </ActionForm>
  );
}

export function Structure() {
  const { areas } = useRouteLoaderData("workspace") as Index;
  const areaOptions = areas.map((a) => ({ id: a.id, label: a.name }));
  const topicOptions = areas.flatMap((a) => a.topics.map((t) => ({ id: t.id, label: `${a.name} / ${t.name}` })));
  return (
    <>
      <h2>Estrutura</h2>
      <Create level="areas" label="Nova área" />
      {areas.map((area) => (
        <div key={area.id} className="card">
          <Item level="areas" id={area.id} name={area.name} />
          <div className="indent">
            {area.topics.map((topic) => (
              <div key={topic.id}>
                <Item level="topics" id={topic.id} name={topic.name} parents={areaOptions} parentId={area.id} />
                <div className="indent">
                  {topic.subtopics.map((s) => <Item key={s.id} level="subtopics" id={s.id} name={s.name} parents={topicOptions} parentId={topic.id} />)}
                  <Create level="subtopics" parent={topic.id} label="Novo subtópico" />
                </div>
              </div>
            ))}
            <Create level="topics" parent={area.id} label="Novo tópico" />
          </div>
        </div>
      ))}
    </>
  );
}
