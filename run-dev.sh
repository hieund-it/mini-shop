#!/usr/bin/env bash
# run-dev.sh — Run MiniShop API locally in Development mode using .env variables
# Usage: ./run-dev.sh
# Requires: Docker SQL Server running (docker compose up -d sqlserver)
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"

# Validate .env exists
if [ ! -f .env ]; then
  echo "ERROR: .env not found. Copy .env.example to .env and fill in values."
  exit 1
fi

# Export all vars from .env (skip comments and blank lines)
set -a
# shellcheck disable=SC1091
source .env
set +a

# Validate required vars
: "${SA_PASSWORD:?SA_PASSWORD is required in .env}"
: "${JWT__SECRET:?JWT__SECRET is required in .env (min 32 chars)}"

# Override connection string to target Docker SQL Server (localhost:1433 with SA credentials)
export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=MiniShopDB;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=True;"

# Set listen port for dotnet run (API_PORT from .env; launchSettings.json is ignored when env var is set)
export ASPNETCORE_HTTP_PORTS="${API_PORT:-5000}"

echo "Starting MiniShop API in Development mode..."
echo "  DB : localhost:1433 → MiniShopDB"
echo "  URL: http://localhost:${ASPNETCORE_HTTP_PORTS}"
echo ""

dotnet run --project src/MiniShop.Presentation/MiniShop.Presentation.csproj
