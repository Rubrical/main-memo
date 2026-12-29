# Gera os arquivos do painel sem precisar de Node no servidor:
#   docker build -f src/main-memo-web/Dockerfile --output deploy/web .
FROM docker.io/library/node:24-alpine AS build
WORKDIR /app
COPY src/main-memo-web/package.json src/main-memo-web/package-lock.json ./
RUN npm ci
COPY src/main-memo-web/ ./
RUN npm run build

FROM scratch
COPY --from=build /app/dist/ /
