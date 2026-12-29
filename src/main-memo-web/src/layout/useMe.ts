import { useRouteLoaderData } from "react-router";
import type { Me } from "../types/me";

/** O usuário logado, carregado pela rota raiz. */
export function useMe() {
  return useRouteLoaderData("shell") as Me;
}
