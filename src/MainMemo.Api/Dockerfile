FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY Directory.Build.props global.json ./
COPY src/MainMemo.Core/ src/MainMemo.Core/
COPY src/MainMemo.Api/ src/MainMemo.Api/
RUN dotnet publish src/MainMemo.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "MainMemo.Api.dll"]
