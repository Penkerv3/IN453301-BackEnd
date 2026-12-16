# syntax=docker/dockerfile:1
# TODO(bt04-3.3): image for the email worker, same pattern as the API Dockerfile.
#   Build context = the project root (compose: build: { context: ., dockerfile: worker/Dockerfile }),
#   so paths start with worker/:  COPY worker/EduHub.EmailWorker.csproj worker/  ...
#   The worker has no HTTP endpoint: the final stage can use mcr.microsoft.com/dotnet/runtime:10.0.
#   ENTRYPOINT ["dotnet", "EduHub.EmailWorker.dll"]

# ---- Stage 1: build with the SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY worker/EduHub.EmailWorker.csproj worker/
RUN dotnet restore worker/EduHub.EmailWorker.csproj
COPY worker/ worker/
RUN dotnet publish worker/EduHub.EmailWorker.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: plain .NET runtime (no HTTP endpoint) ----
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "EduHub.EmailWorker.dll"]
