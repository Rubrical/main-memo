export class ApiError extends Error {
  constructor(public status: number, public code: string, message: string, public current?: unknown) {
    super(message);
  }
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set("X-Requested-With", "XMLHttpRequest"); // PN-04: Access responde 401 em vez de redirecionar
  if (init.body) headers.set("Content-Type", "application/json");

  const res = await fetch(`/api${path}`, { ...init, headers });
  if (res.status === 401) {
    window.location.reload(); // refaz o login do Access
    return new Promise<never>(() => {});
  }
  if (!res.ok) {
    const e = await res.json().catch(() => ({}));
    throw new ApiError(res.status, e.code ?? "unknown", e.message ?? res.statusText, e.current);
  }
  return res.status === 204 ? (undefined as T) : res.json();
}

export const send = <T = unknown>(method: string, path: string, body?: unknown) =>
  api<T>(path, { method, body: body === undefined ? undefined : JSON.stringify(body) });
