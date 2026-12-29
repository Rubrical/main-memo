import { useFetcher } from "react-router";
import type { ActionResult } from "../../shared/action";
import { NewToken } from "./NewToken";

export function CreateClientForm() {
  const fetcher = useFetcher<ActionResult>();

  return (
    <>
      <fetcher.Form method="post" className="row">
        <input
          name="name"
          placeholder="Claude Code - notebook"
          aria-label="Nome do cliente"
          maxLength={60}
          required
        />
        <select name="transport" aria-label="Transporte">
          <option value="header">Token no header</option>
          <option value="url">Token na URL</option>
        </select>
        <button name="intent" value="create">
          Criar
        </button>
      </fetcher.Form>
      <NewToken result={fetcher.data} />
    </>
  );
}
