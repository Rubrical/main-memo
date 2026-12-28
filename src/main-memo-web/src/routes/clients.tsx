import { useFetcher, useLoaderData } from "react-router";
import { api, send } from "../api";
import type { Client } from "../types";
import { ActionForm, action, when, type Result } from "../ui";

export const loader = () => api<Client[]>("/clients");

export const clientsAction = action(({ intent, id, name, transport }) =>
  intent === "create" ? send("POST", "/clients", { name, transport }) : send("POST", `/clients/${id}/${intent}`));

/** PN-07: o token vem só na resposta da action e não é guardado. */
function NewToken({ result }: { result?: Result }) {
  const token = (result?.data as { token?: string } | undefined)?.token;
  if (result?.error) return <p className="error" role="alert">{result.error}</p>;
  return token ? <p className="token">Copie agora, o token não aparece de novo:<code>{token}</code></p> : null;
}

function Row({ client }: { client: Client }) {
  const fetcher = useFetcher<Result>();
  const button = (intent: string, label: string, confirm?: string) => (
    <button name="intent" value={intent} onClick={(e) => { if (confirm && !window.confirm(confirm)) e.preventDefault(); }}>{label}</button>
  );
  return (
    <div className={`card ${client.status === "blocked" ? "alert" : ""}`}>
      <strong>{client.name}</strong> <small>{client.transport} · {client.tokenPrefix}… · {client.status}</small>
      <p><small>{client.permissions.join(", ")} · vinculado a {client.boundClientName ?? "ninguém"} · último uso {client.lastUsedAt ? when(client.lastUsedAt) : "nunca"}</small></p>
      {client.blockedReason && <p>{client.blockedReason}</p>}
      {client.status !== "revoked" && (
        <fetcher.Form method="post" className="row">
          <input type="hidden" name="id" value={client.id} />
          {client.status === "blocked" && button("unblock", "Era eu")}
          {button("rotate", "Trocar token", "O token atual deixa de funcionar. Continuar?")}
          {button("revoke", "Revogar", "Revogar o cliente?")}
        </fetcher.Form>
      )}
      <NewToken result={fetcher.data} />
    </div>
  );
}

export function ClientsPage() {
  const clients = useLoaderData<typeof loader>();
  const create = useFetcher<Result>();
  return (
    <div className="content">
      <h2>Clientes</h2>
      <create.Form method="post" className="row">
        <input name="name" placeholder="Claude Code - notebook" aria-label="Nome do cliente" maxLength={60} required />
        <select name="transport" aria-label="Transporte"><option value="header">Token no header</option><option value="url">Token na URL</option></select>
        <button name="intent" value="create">Criar</button>
      </create.Form>
      <NewToken result={create.data} />
      {clients.map((c) => <Row key={c.id} client={c} />)}
    </div>
  );
}
