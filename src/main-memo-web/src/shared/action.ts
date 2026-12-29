import type { ActionFunctionArgs } from "react-router";
import { ApiError } from "../api/ApiError";

/** O que uma action devolve para a tela. */
export type ActionResult = {
  data?: unknown;
  error?: string;
  conflict?: unknown;
};

type FormFields = Record<string, string>;
type Run = (form: FormFields, args: ActionFunctionArgs) => Promise<unknown>;

/** Envolve uma action: erros da API viram dados para a tela, sem derrubar a rota. */
export function action(run: Run) {
  return async (args: ActionFunctionArgs) => {
    const form = Object.fromEntries(await args.request.formData()) as FormFields;

    try {
      const data = await run(form, args);
      return data instanceof Response ? data : { data: data ?? true };
    } catch (error) {
      if (!(error instanceof ApiError)) throw error;

      const conflict = error.code === "version_conflict" ? error.current : undefined;
      return { error: error.message, conflict };
    }
  };
}
