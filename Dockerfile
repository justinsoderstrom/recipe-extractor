# syntax=docker/dockerfile:1
# Multi-stage build: SDKs are used to build, only the small ASP.NET runtime ships.

# 1. Build the React app.
FROM node:26-alpine AS web
WORKDIR /web
COPY src/web/package.json src/web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/web/ ./
RUN npm run build

# 2. Build and publish the .NET app. Project files are copied first so the restore
#    layer is cached until a dependency actually changes.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY global.json Directory.Build.props nuget.config ./
COPY src/api/RecipeExtractor.Api.csproj src/api/packages.lock.json src/api/
COPY src/modules/Ingestion/RecipeExtractor.Modules.Ingestion.csproj src/modules/Ingestion/packages.lock.json src/modules/Ingestion/
COPY src/modules/Processing/RecipeExtractor.Modules.Processing.csproj src/modules/Processing/packages.lock.json src/modules/Processing/
COPY src/modules/Recipes/RecipeExtractor.Modules.Recipes.csproj src/modules/Recipes/packages.lock.json src/modules/Recipes/
COPY src/modules/Notifications/RecipeExtractor.Modules.Notifications.csproj src/modules/Notifications/packages.lock.json src/modules/Notifications/
RUN dotnet restore src/api/RecipeExtractor.Api.csproj --locked-mode
COPY src/api/ src/api/
COPY src/modules/ src/modules/
COPY --from=web /web/dist src/api/wwwroot/
RUN dotnet publish src/api/RecipeExtractor.Api.csproj --configuration Release --no-restore --output /app

# 3. Runtime image. Runs as the image's non-root "app" user unless compose overrides it.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__RecipeExtractor="Data Source=/data/recipe-extractor.db"
COPY --from=api /app ./
# Create /data owned by the app user, so an unmounted (anonymous) volume is writable too.
RUN mkdir /data && chown $APP_UID /data
USER $APP_UID
EXPOSE 8080
VOLUME ["/data"]
ENTRYPOINT ["dotnet", "RecipeExtractor.Api.dll"]
