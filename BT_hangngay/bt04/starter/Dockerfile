# syntax=docker/dockerfile:1
# TODO(bt04-1.1): multi-stage image for the API in src/ (build context = this folder).
#
# Stage 1 "build" (FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build):
#   - WORKDIR /src
#   - COPY only src/EduHub.MiniApi.csproj, then RUN dotnet restore   (layer cache: restore only when packages change)
#   - COPY the rest of src/, then RUN dotnet publish ... -c Release -o /app/publish --no-restore
#
# Stage 2 (FROM mcr.microsoft.com/dotnet/aspnet:10.0):
#   - WORKDIR /app, COPY --from=build /app/publish .
#   - EXPOSE 8080
#   - USER $APP_UID                     (the image ships a non-root user; do not run as root)
#   - ENTRYPOINT ["dotnet", "EduHub.MiniApi.dll"]
#   - no password or connection string in this file: compose passes them at run time

# ---- Stage 1: build with the SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduHub.MiniApi.csproj src/
RUN dotnet restore src/EduHub.MiniApi.csproj
COPY src/ src/
RUN dotnet publish src/EduHub.MiniApi.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: run on the ASP.NET runtime image ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EduHub.MiniApi.dll"]
