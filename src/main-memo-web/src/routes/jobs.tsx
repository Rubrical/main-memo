import { useLoaderData } from "react-router";
import { api, send } from "../api";
import type { Job } from "../types";
import { ActionForm, action } from "../ui";

export const loader = () => api<Job[]>("/jobs");

export const jobsAction = action(({ intent, id, version, kind, title, body, when, recurrence, result }) => {
  if (intent === "create") return send("POST", "/jobs", { kind, title, body, localDatetime: when, recurrence });
  return send("POST", `/jobs/${id}/${intent}`, { expectedVersion: Number(version), result });
});

function Item({ job }: { job: Job }) {
  const active = ["open", "scheduled", "sending", "failed"].includes(job.status);
  return (
    <div className={`card ${job.status === "failed" ? "alert" : ""}`}>
      <strong>{job.title}</strong> <small>{job.status}{job.recurrence !== "none" && ` · ${job.recurrence}`}</small>
      {job.dueText && <p><small>{job.dueText}</small></p>}
      {job.body && <p className="text">{job.body}</p>}
      {job.result && <p className="text">Resultado: {job.result}</p>}
      {job.lastError && <p className="error">Falha: {job.lastError}</p>}
      {active && (
        <ActionForm className="row">
          <input type="hidden" name="id" value={job.id} /><input type="hidden" name="version" value={job.version} />
          {job.kind === "task" && <><input name="result" placeholder="Resultado (opcional)" aria-label="Resultado" /><button name="intent" value="complete">Concluir</button></>}
          <button name="intent" value="cancel">Cancelar</button>
        </ActionForm>
      )}
    </div>
  );
}

export function JobsPage() {
  const jobs = useLoaderData<typeof loader>();
  const failed = jobs.filter((j) => j.status === "failed");
  return (
    <div className="content">
      <h2>Lembretes e pendências</h2>
      {failed.length > 0 && <p className="error" role="alert">{failed.length} lembrete(s) falharam.</p>}
      <ActionForm className="card" key={jobs.length}>
        <input type="hidden" name="intent" value="create" />
        <select name="kind" aria-label="Tipo"><option value="reminder">Lembrete</option><option value="task">Pendência</option></select>
        <input name="title" placeholder="Título" aria-label="Título" maxLength={200} required />
        <textarea name="body" placeholder="Detalhes (opcional)" aria-label="Detalhes" rows={2} />
        <div className="row">
          <label>Quando (lembrete) <input name="when" type="datetime-local" /></label>
          <select name="recurrence" aria-label="Repetição">
            <option value="none">Uma vez</option><option value="daily">Diário</option><option value="weekly">Semanal</option>
            <option value="monthly">Mensal</option><option value="yearly">Anual</option>
          </select>
        </div>
        <button>Criar</button>
      </ActionForm>
      {jobs.map((j) => <Item key={j.id} job={j} />)}
    </div>
  );
}
