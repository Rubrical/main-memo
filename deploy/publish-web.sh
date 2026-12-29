#!/usr/bin/env bash
# Gera o painel em um contêiner e copia para a pasta que o nginx serve.
# Uso: deploy/publish-web.sh [destino]   (padrão: /var/www/main-memo)
set -euo pipefail
cd "$(dirname "$0")/.."
TARGET=${1:-/var/www/main-memo}
ENGINE=$(command -v docker || command -v podman)

rm -rf deploy/web
"$ENGINE" build -f src/main-memo-web/Dockerfile --target files --output deploy/web .
chmod -R a+rX deploy/web      # o build cria a pasta só para o dono; o nginx precisa ler

SUDO=""
[ -w "$(dirname "$TARGET")" ] || SUDO=sudo
$SUDO mkdir -p "$TARGET"
$SUDO cp -r deploy/web/. "$TARGET"/
echo "Painel publicado em $TARGET"
