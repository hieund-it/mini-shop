# ── Stage 1: Restore dependencies (cached layer) ────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS restore

WORKDIR /src

# Copy solution + all project files first to maximize Docker layer cache.
# Re-restore only when .csproj or .sln files change, not on every source edit.
COPY mini-shop.sln ./
COPY src/MiniShop.Core/MiniShop.Core.csproj                    src/MiniShop.Core/
COPY src/MiniShop.Application/MiniShop.Application.csproj      src/MiniShop.Application/
COPY src/MiniShop.Infrastructure/MiniShop.Infrastructure.csproj src/MiniShop.Infrastructure/
COPY src/MiniShop.Setup/MiniShop.Setup.csproj                  src/MiniShop.Setup/
COPY src/MiniShop.Presentation/MiniShop.Presentation.csproj    src/MiniShop.Presentation/
COPY tests/MiniShop.Tests/MiniShop.Tests.csproj                tests/MiniShop.Tests/

RUN dotnet restore

# ── Stage 2: Build & Publish ─────────────────────────────────────────────────
FROM restore AS publish

# Copy full source now that restore cache is warmed
COPY . .

RUN dotnet publish src/MiniShop.Presentation/MiniShop.Presentation.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

# ── Stage 3: Runtime image ───────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

# Install curl for HEALTHCHECK (aspnet base image is Debian-based)
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Create non-root user — running as root inside a container is a security risk
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser

WORKDIR /app

# Copy published output from build stage
COPY --from=publish /app/publish .

# Create logs directory and assign ownership before switching user
RUN mkdir -p /app/logs && chown -R appuser:appgroup /app

USER appuser

# Use port 8080 — non-root users cannot bind to ports < 1024
EXPOSE 8080

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
# LOG_DIR points Serilog to the mounted volume (see docker-compose.yml api-logs volume)
ENV LOG_DIR=/app/logs

# Health check: wait 40s for startup, then poll /health every 30s
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "MiniShop.Presentation.dll"]
