import { useLoaderData } from "react-router";
import { api, send } from "../../api/client";
import { action } from "../../shared/action";
import { ErrorMessage } from "../../shared/ErrorMessage";
import type { Job } from "../../types/job";
import { CreateJobForm } from "./CreateJobForm";
import { JobCard } from "./JobCard";

export const jobsLoader = () => api<Job[]>("/jobs");

export const jobsAction = action((form) => {
  if (form.intent === "create") {
    const { kind, title, body, recurrence, when: localDatetime } = form;

    return send("POST", "/jobs", { kind, title, body, localDatetime, recurrence });
  }

  return send("POST", `/jobs/${form.id}/${form.intent}`, {
    expectedVersion: Number(form.version),
    result: form.result,
  });
});

export function JobsPage() {
  const jobs = useLoaderData<typeof jobsLoader>();
  const failed = jobs.filter((job) => job.status === "failed").length;

  return (
    <div className="content">
      <h2>Lembretes e pendências</h2>
      <ErrorMessage text={failed > 0 ? `${failed} lembrete(s) falharam.` : undefined} />
      <CreateJobForm key={jobs.length} />
      {jobs.map((job) => (
        <JobCard key={job.id} job={job} />
      ))}
    </div>
  );
}
