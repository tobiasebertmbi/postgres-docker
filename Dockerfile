# ── Stage 1: restore & publish ─────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file and restore dependencies as a separate layer for caching
COPY src/DemoApp/DemoApp.csproj DemoApp/
RUN dotnet restore DemoApp/DemoApp.csproj

# Copy remaining source and publish a self-contained, trimmed release build
COPY src/DemoApp/ DemoApp/
RUN dotnet publish DemoApp/DemoApp.csproj \
        --configuration Release \
        --no-restore \
        --output /app/publish

# ── Stage 2: runtime image ─────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final

# Change to non-root user
USER app

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "DemoApp.dll"]
