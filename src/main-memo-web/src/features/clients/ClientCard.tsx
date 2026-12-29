import { useFetcher } from "react-router";
import type { ActionResult } from "../../shared/action";
import { formatDateTime } from "../../shared/format";
import type { Client } from "../../types/client";
import { ClientButtons } from "./ClientButtons";
import { NewToken } from "./NewToken";

export function ClientCard({ client }: { client: Client }) {
  const fetcher = useFetcher<ActionResult>();
  const lastUse = client.lastUsedAt ? formatDateTime(client.lastUsedAt) : "nunca";

  return (
    <div className={client.status === "blocked" ? "card alert" : "card"}>
      <strong>{client.name}</strong>{" "}
      <small>
        {client.transport} · {client.tokenPrefix}… · {client.status}
      </small>
      <p>
        <small>
          {client.permissions.join(", ")} · vinculado a {client.boundClientName ?? "ninguém"} ·
          último uso {lastUse}
        </small>
      </p>
      {client.blockedReason && <p>{client.blockedReason}</p>}
      {client.status !== "revoked" && (
        <fetcher.Form method="post" className="row">
          <ClientButtons client={client} />
        </fetcher.Form>
      )}
      <NewToken result={fetcher.data} />
    </div>
  );
}
