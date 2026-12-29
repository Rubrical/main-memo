#!/usr/bin/env bash
# Métricas de CPU, RAM e disco: durante os testes e com o Compose em idle. Uso: metrics.sh [segundos-de-idle]
set -euo pipefail
cd "$(dirname "$0")/.."
IDLE=${1:-180}
dc() { podman compose -f deploy/compose.yaml -f deploy/compose.local.yaml -f scripts/compose.metrics.yaml "$@" >/dev/null 2>&1; }
sample() { python3 -I scripts/metrics.py "$@"; }
size() { du -sh "$1" | cut -f1; }

scripts/db.sh start
dotnet build MainMemo.slnx -v q >/dev/null
(cd src/main-memo-web && npm run build >/dev/null)

echo; echo "== Testes (dotnet test) =="
dc down || true
sample --container main-memo-db -- dotnet test MainMemo.slnx --no-build

echo; echo "== Idle (API + Postgres em contêiner) =="
dc up -d --build
sleep 20 # partida: migrations e primeira rotina
curl -sf -o /dev/null "http://127.0.0.1:${API_PORT:-8080}/health/db"
echo "aguardando 60 s para assentar..."; sleep 60
sample --seconds "$IDLE" --container deploy_api_1 --container deploy_db_1

echo; echo "== Disco =="
OUT=$(mktemp -d); trap 'rm -rf "$OUT"' EXIT
dotnet publish src/MainMemo.Api -c Release -o "$OUT" -v q >/dev/null
echo "publish da API (Release):  $(size "$OUT")"
echo "painel (dist):             $(size src/main-memo-web/dist)"
podman images --format '{{.Repository}}:{{.Tag}} {{.Size}}' | grep -E '/main-memo-api:latest|/postgres:18-alpine' | sed 's/^/imagem /'
echo "banco main_memo:           $(podman exec deploy_db_1 psql -U postgres -d main_memo -Atc 'select pg_size_pretty(pg_database_size(current_database()))')"
echo "volume do Postgres:        $(podman exec deploy_db_1 du -sh /var/lib/postgresql | cut -f1)"
