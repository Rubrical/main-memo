import type { ActionResult } from "../../shared/action";
import { ErrorMessage } from "../../shared/ErrorMessage";

/** PN-07: o token vem só na resposta da action e não é guardado. */
export function NewToken({ result }: { result?: ActionResult }) {
  if (result?.error) return <ErrorMessage text={result.error} />;

  const token = (result?.data as { token?: string } | undefined)?.token;
  if (!token) return null;

  return (
    <p className="token">
      Copie agora, o token não aparece de novo:
      <code>{token}</code>
    </p>
  );
}
