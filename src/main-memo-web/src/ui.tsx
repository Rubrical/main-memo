import { type ComponentProps, type ReactNode } from "react";
import { useFetcher, type ActionFunctionArgs } from "react-router";
import { ApiError } from "./api";

export type Result = { error?: string; conflict?: unknown; data?: unknown };
type Form = Record<string, string>;

/** Envolve uma action: erros da API viram dados para a tela, sem derrubar a rota. */
export const action = (run: (form: Form, args: ActionFunctionArgs) => Promise<unknown>) => async (args: ActionFunctionArgs) => {
  const form = Object.fromEntries(await args.request.formData()) as Form;
  try {
    const data = await run(form, args);
    return data instanceof Response ? data : { data };
  } catch (e) {
    if (!(e instanceof ApiError)) throw e;
    return { error: e.message, conflict: e.code === "version_conflict" ? e.current : undefined };
  }
};

/** Formulário que grava sem navegar, mostra o erro e pode pedir confirmação. */
export function ActionForm({ confirm, children, ...props }: { confirm?: string; children: ReactNode } & ComponentProps<"form">) {
  const fetcher = useFetcher<Result>();
  return (
    <fetcher.Form method="post" {...(props as object)} onSubmit={(e) => { if (confirm && !window.confirm(confirm)) e.preventDefault(); }}>
      {children}
      {fetcher.data?.error && <p className="error" role="alert">{fetcher.data.error}</p>}
    </fetcher.Form>
  );
}

export const when = (iso: string) => new Date(iso).toLocaleString("pt-BR");
