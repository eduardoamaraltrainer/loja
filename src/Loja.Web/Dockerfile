# syntax=docker/dockerfile:1
# Build context: raiz do repositório  ->  docker build -f src/Loja.Web/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY global.json ./
COPY src/Loja.Web/Loja.Web.csproj src/Loja.Web/
RUN dotnet restore src/Loja.Web/Loja.Web.csproj
COPY src/Loja.Web/ src/Loja.Web/
RUN dotnet publish src/Loja.Web/Loja.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Loja.Web.dll"]
