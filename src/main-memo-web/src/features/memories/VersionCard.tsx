import { ActionForm } from "../../shared/ActionForm";
import { formatDateTime } from "../../shared/format";
import { HiddenFields } from "../../shared/HiddenFields";
import type { Version } from "../../types/memory";
import { DiffText } from "./DiffText";

type Props = {
  version: Version;
  previous?: Version;
  currentVersion: number;
};

export function VersionCard({ version, previous, currentVersion }: Props) {
  return (
    <div className="card">
      <small>
        v{version.version} · {version.writtenBy}
        {version.writtenVia && ` via ${version.writtenVia}`} · {formatDateTime(version.writtenAt)}
      </small>
      <DiffText before={previous?.content ?? version.content} after={version.content} />
      {version.version !== currentVersion && (
        <ActionForm confirm={`Reverter para a versão ${version.version}?`}>
          <HiddenFields values={{ current: currentVersion, to: version.version }} />
          <button>Reverter para esta</button>
        </ActionForm>
      )}
    </div>
  );
}
