# syntax=docker/dockerfile:1
# Multi-stage build for EduHub.Api (.NET 10). Build context = this folder (the solution root).

# ---- Stage 1: build with the SDK (heavy; thrown away afterwards) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Copy the .csproj first and restore: Docker reuses this layer until a package changes.
COPY src/EduHub.Api/EduHub.Api.csproj src/EduHub.Api/
RUN dotnet restore src/EduHub.Api/EduHub.Api.csproj
COPY src/EduHub.Api/ src/EduHub.Api/
RUN dotnet publish src/EduHub.Api/EduHub.Api.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: run on the light ASP.NET runtime image, as a non-root user ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# Properties/launchSettings.json (port 5082) is only for dotnet run and is not published; inside a container listen on 8080.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
# No secret here: the connection string comes from the environment at run time (see docker-compose.yml).
ENTRYPOINT ["dotnet", "EduHub.Api.dll"]
