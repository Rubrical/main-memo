import { Link, useLoaderData, type LoaderFunctionArgs } from "react-router";
import { api, send } from "../../api/client";
import { action } from "../../shared/action";
import type { History } from "../../types/memory";
import { EventList } from "./EventList";
import { VersionCard } from "./VersionCard";

export const historyLoader = ({ params }: LoaderFunctionArgs) =>
  api<History>(`/memories/${params.memoryId}/history`);

export const revertAction = action(({ current, to }, { params }) =>
  send("POST", `/memories/${params.memoryId}/revert`, {
    expectedVersion: Number(current),
    toVersion: Number(to),
  }),
);

export function HistoryPage() {
  const { id, versions, events } = useLoaderData<typeof historyLoader>();

  return (
    <>
      <h2>
        <Link to=".." relative="path">
          #{id}
        </Link>{" "}
        / Histórico
      </h2>
      {versions.map((version, index) => (
        <VersionCard
          key={version.version}
          version={version}
          previous={versions[index + 1]}
          currentVersion={versions[0].version}
        />
      ))}
      <EventList events={events} />
    </>
  );
}
