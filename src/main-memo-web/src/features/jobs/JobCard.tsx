import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import type { Job } from "../../types/job";

const ACTIVE = ["open", "scheduled", "sending", "failed"];

export function JobCard({ job }: { job: Job }) {
  return (
    <div className={job.status === "failed" ? "card alert" : "card"}>
      <strong>{job.title}</strong>{" "}
      <small>
        {job.status}
        {job.recurrence !== "none" && ` · ${job.recurrence}`}
      </small>
      {job.dueText && (
        <p>
          <small>{job.dueText}</small>
        </p>
      )}
      {job.body && <p className="text">{job.body}</p>}
      {job.result && <p className="text">Resultado: {job.result}</p>}
      {job.lastError && <p className="error">Falha: {job.lastError}</p>}
      {ACTIVE.includes(job.status) && (
        <ActionForm className="row">
          <HiddenFields values={{ id: job.id, version: job.version }} />
          {job.kind === "task" && (
            <>
              <input name="result" placeholder="Resultado (opcional)" aria-label="Resultado" />
              <button name="intent" value="complete">
                Concluir
              </button>
            </>
          )}
          <button name="intent" value="cancel">
            Cancelar
          </button>
        </ActionForm>
      )}
    </div>
  );
}
