# syntax=docker/dockerfile:1
# bt04-1.1: multi-stage image for the API (src/). Build context = this folder.

# ---- Stage 1: build with the SDK (heavy; not part of the final image) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Copy only the .csproj and restore first: this layer is reused until a package changes.
COPY src/EduHub.MiniApi.csproj src/
RUN dotnet restore src/EduHub.MiniApi.csproj
COPY src/ src/
RUN dotnet publish src/EduHub.MiniApi.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: run on the small ASP.NET runtime image ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# Kestrel listens on 8080 inside the container (the aspnet image default, stated explicitly here).
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# Do not run as root: the image ships a non-root user whose id is in $APP_UID.
USER $APP_UID
# No connection string or password here: compose passes them as environment variables.
ENTRYPOINT ["dotnet", "EduHub.MiniApi.dll"]
