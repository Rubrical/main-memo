import { useEffect, useState } from "react";
import { useFetcher } from "react-router";
import type { ActionResult } from "../../shared/action";
import { ErrorMessage } from "../../shared/ErrorMessage";
import type { MemoryDetails } from "../../types/memory";

type Current = { version: number; content: string };

/** O texto digitado fica no estado e sobrevive a um version_conflict. */
export function MemoryEditor({ memory }: { memory: MemoryDetails }) {
  const fetcher = useFetcher<ActionResult>();
  const [text, setText] = useState(memory.content);
  const [external, setExternal] = useState(memory.external);
  const [baseVersion, setBaseVersion] = useState(memory.version);

  const conflict = fetcher.data?.conflict as Current | undefined;
  const savedVersion = (fetcher.data?.data as { version?: number } | undefined)?.version;

  // Depois de salvar, ou de ver o conflito, a próxima gravação parte da versão nova.
  useEffect(() => {
    if (conflict) setBaseVersion(conflict.version);
  }, [conflict]);

  useEffect(() => {
    if (savedVersion) setBaseVersion(savedVersion);
  }, [savedVersion]);

  return (
    <fetcher.Form method="post">
      <input type="hidden" name="version" value={baseVersion} />
      {conflict && (
        <ErrorMessage
          text={`Outra pessoa ou agente gravou a versão ${conflict.version}. Compare, ajuste e salve de novo.`}
        />
      )}
      <div className={conflict ? "compare" : undefined}>
        <label>
          Seu texto
          <textarea
            name="content"
            rows={10}
            value={text}
            onChange={(event) => setText(event.target.value)}
            required
          />
        </label>
        {conflict && (
          <label>
            Versão atual
            <textarea rows={10} value={conflict.content} readOnly />
          </label>
        )}
      </div>
      <label className="row">
        <input
          type="checkbox"
          name="external"
          checked={external}
          onChange={(event) => setExternal(event.target.checked)}
        />{" "}
        Conteúdo externo (RN-13)
      </label>
      <button name="intent" value="save">
        Salvar
      </button>
      <ErrorMessage text={conflict ? undefined : fetcher.data?.error} />
    </fetcher.Form>
  );
}
