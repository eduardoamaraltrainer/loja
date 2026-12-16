# syntax=docker/dockerfile:1
# Build context: raiz do repositório  ->  docker build -f src/Loja.Catalog.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo
COPY global.json ./
COPY src/Loja.Catalog.Api/Loja.Catalog.Api.csproj src/Loja.Catalog.Api/
RUN dotnet restore src/Loja.Catalog.Api/Loja.Catalog.Api.csproj
COPY src/Loja.Catalog.Api/ src/Loja.Catalog.Api/
RUN dotnet publish src/Loja.Catalog.Api/Loja.Catalog.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Loja.Catalog.Api.dll"]
