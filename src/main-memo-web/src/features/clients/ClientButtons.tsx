import type { MouseEvent } from "react";
import { HiddenFields } from "../../shared/HiddenFields";
import type { Client } from "../../types/client";

function confirmFirst(question: string) {
  return (event: MouseEvent) => {
    if (!window.confirm(question)) event.preventDefault();
  };
}

export function ClientButtons({ client }: { client: Client }) {
  return (
    <>
      <HiddenFields values={{ id: client.id }} />
      {client.status === "blocked" && (
        <button name="intent" value="unblock">
          Era eu
        </button>
      )}
      <button
        name="intent"
        value="rotate"
        onClick={confirmFirst("O token atual deixa de funcionar. Continuar?")}
      >
        Trocar token
      </button>
      <button name="intent" value="revoke" onClick={confirmFirst("Revogar o cliente?")}>
        Revogar
      </button>
    </>
  );
}
