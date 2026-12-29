# Painel. Imagem que o servidor usa:
#   docker build -f src/main-memo-web/Dockerfile -t main-memo-web .
# Só os arquivos, para um nginx instalado no sistema (deploy/publish-web.sh):
#   docker build -f src/main-memo-web/Dockerfile --target files --output deploy/web .
FROM docker.io/library/node:24-alpine AS build
WORKDIR /app
COPY src/main-memo-web/package.json src/main-memo-web/package-lock.json ./
RUN npm ci
COPY src/main-memo-web/ ./
RUN npm run build

FROM scratch AS files
COPY --from=build /app/dist/ /

FROM docker.io/library/nginx:alpine
COPY src/main-memo-web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/ /usr/share/nginx/html/
