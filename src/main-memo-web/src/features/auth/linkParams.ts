/** Os parâmetros do link recebido por e-mail. */
export function linkParams(url: string) {
  const query = new URL(url).searchParams;

  return {
    userId: Number(query.get("usuario")),
    email: query.get("email") ?? "",
    token: query.get("token") ?? "",
  };
}
