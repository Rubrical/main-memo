#!/usr/bin/env bash
# Sobe o Postgres, a API (http://localhost:5080) e o painel (http://localhost:5173). Ctrl+C encerra a API e o painel.
set -euo pipefail
cd "$(dirname "$0")/.."

scripts/db.sh start
[ -d src/main-memo-web/node_modules ] || (cd src/main-memo-web && npm ci)

trap 'kill $(jobs -p) 2>/dev/null || true' EXIT

dotnet run --project src/MainMemo.Api &
(cd src/main-memo-web && exec npm run dev -- --strictPort) &

wait -n    # se um dos dois cair, encerra o outro
