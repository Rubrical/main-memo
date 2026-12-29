import type { ReactNode } from "react";
import { useFetcher } from "react-router";
import type { ActionResult } from "./action";
import { ErrorMessage } from "./ErrorMessage";

type Props = {
  children: ReactNode;
  className?: string;
  /** Pergunta antes de enviar. */
  confirm?: string;
  /** Mensagem mostrada quando dá certo. */
  success?: string;
};

/** Formulário que grava sem navegar e mostra o erro logo abaixo. */
export function ActionForm({ children, className, confirm, success }: Props) {
  const fetcher = useFetcher<ActionResult>();

  return (
    <fetcher.Form
      method="post"
      className={className}
      onSubmit={(event) => {
        if (confirm && !window.confirm(confirm)) event.preventDefault();
      }}
    >
      {children}
      <ErrorMessage text={fetcher.data?.error} />
      {success && fetcher.data?.data !== undefined && <p role="status">{success}</p>}
    </fetcher.Form>
  );
}
