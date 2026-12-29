import { useRouteError } from "react-router";

export function Failure() {
  const error = useRouteError();

  return (
    <p className="error" role="alert">
      {error instanceof Error ? error.message : "Algo falhou."} <a href="/">Voltar ao início</a>
    </p>
  );
}
