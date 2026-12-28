import { Link, useLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../api";
import { diff } from "../diff";
import type { History } from "../types";
import { ActionForm, action, when } from "../ui";

export const loader = ({ params }: LoaderFunctionArgs) => api<History>(`/memories/${params.memoryId}/history`);

export const revertAction = action(({ current, to }, { params }) =>
  send("POST", `/memories/${params.memoryId}/revert`, { expectedVersion: Number(current), toVersion: Number(to) }));

export function HistoryPage() {
  const { id, versions, events } = useLoaderData<typeof loader>();
  return (
    <>
      <h2><Link to=".." relative="path">#{id}</Link> / Histórico</h2>
      {versions.map((v, i) => (
        <div key={v.version} className="card">
          <small>v{v.version} · {v.writtenBy}{v.writtenVia && ` via ${v.writtenVia}`} · {when(v.writtenAt)}</small>
          <p className="text">
            {diff(versions[i + 1]?.content ?? v.content, v.content).map((p, n) =>
              p.kind === "added" ? <ins key={n}>{p.text}</ins> : p.kind === "removed" ? <del key={n}>{p.text}</del> : p.text)}
          </p>
          {i > 0 && (
            <ActionForm confirm={`Reverter para a versão ${v.version}?`}>
              <input type="hidden" name="current" value={versions[0].version} /><input type="hidden" name="to" value={v.version} />
              <button>Reverter para esta</button>
            </ActionForm>
          )}
        </div>
      ))}
      <h3>Eventos</h3>
      <ul>
        {events.map((e, i) => (
          <li key={i}>{when(e.at)}: {e.action}{e.relatedId && ` #${e.relatedId}`} · {e.actor ?? "rotina"}{e.client && ` via ${e.client}`}</li>
        ))}
      </ul>
    </>
  );
}
