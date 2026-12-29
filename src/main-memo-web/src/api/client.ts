import { redirect } from "react-router";
import { ApiError } from "./ApiError";

/** Chama a API do painel. Sem sessão, leva para a tela de entrada. */
export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set("X-Requested-With", "XMLHttpRequest"); // proteção contra CSRF (PN-05)
  if (init.body) headers.set("Content-Type", "application/json");

  const response = await fetch(`/api${path}`, { ...init, headers });

  if (response.status === 401) throw redirect(loginPath());
  if (!response.ok) throw await ApiError.from(response);
  if (response.status === 204) return undefined as T;

  return response.json();
}

export function send<T = unknown>(method: string, path: string, body?: unknown) {
  return api<T>(path, { method, body: body === undefined ? undefined : JSON.stringify(body) });
}

function loginPath() {
  const { pathname, search } = window.location;
  return `/entrar?volta=${encodeURIComponent(pathname + search)}`;
}
