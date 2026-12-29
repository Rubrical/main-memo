# Uma imagem só: a API com o painel em wwwroot.
FROM docker.io/library/node:24-alpine AS panel
WORKDIR /web
COPY src/main-memo-web/package.json src/main-memo-web/package-lock.json ./
RUN npm ci
COPY src/main-memo-web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY Directory.Build.props global.json ./
COPY src/MainMemo.Core/ src/MainMemo.Core/
COPY src/MainMemo.Api/ src/MainMemo.Api/
RUN dotnet publish src/MainMemo.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY --from=panel /web/dist ./wwwroot
RUN mkdir logs && chown $APP_UID logs    # APP_UID é 1654; a pasta montada precisa do mesmo dono
USER $APP_UID
ENTRYPOINT ["dotnet", "MainMemo.Api.dll"]
