#!/usr/bin/env bash
# Postgres local em contêiner (Podman), só em 127.0.0.1. Uso: db.sh [start|stop|status|rm]
set -euo pipefail
NAME=main-memo-db
case "${1:-start}" in
  start)
    podman container exists $NAME || podman create --name $NAME -p 127.0.0.1:${PGPORT:-54329}:5432 \
      -e POSTGRES_HOST_AUTH_METHOD=trust -v main-memo-pg:/var/lib/postgresql docker.io/library/postgres:18-alpine >/dev/null
    podman start $NAME >/dev/null
    until podman exec $NAME pg_isready -q -U postgres -h 127.0.0.1; do sleep 1; done ;;
  stop) podman stop $NAME ;;
  status) podman ps --filter name=$NAME ;;
  rm) podman rm -f $NAME; podman volume rm main-memo-pg ;;
  *) echo "uso: $0 [start|stop|status|rm]"; exit 1 ;;
esac
