#!/usr/bin/env bash
# =============================================================================
# seed.sh — Full database seed for notifications-mockup
#
# What it does:
#   1. Loads reference data (sending_identities, notifications, email_messages,
#      email_notifications, email_suppressions) from scripts/seed.sql via psql
#      running inside the postgres container.
#   2. Imports the email_delivery_events CSV via the REST API.
#
# Usage:
#   ./scripts/seed.sh [CSV_PATH]
#
#   CSV_PATH defaults to /Users/clients/Downloads/email_delivery_event_FEB-2026_partial.csv
#   Override: ./scripts/seed.sh /path/to/your/file.csv
#
# Requirements:
#   - docker compose services must be running  (docker compose up -d)
#   - .env file must exist at the project root
#   - curl must be available on the host
# =============================================================================

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

# ── Read .env ─────────────────────────────────────────────────────────────────
ENV_FILE="$PROJECT_ROOT/.env"
if [[ ! -f "$ENV_FILE" ]]; then
  echo "ERROR: .env not found at $ENV_FILE"
  echo "       Copy .env.example to .env and fill in the values."
  exit 1
fi

# Source the .env file (export each key=value that isn't a comment)
set -a
# shellcheck disable=SC1090
source <(grep -v '^\s*#' "$ENV_FILE" | grep -v '^\s*$')
set +a

POSTGRES_DB="${POSTGRES_DB:-notifications}"
POSTGRES_USER="${POSTGRES_USER:-notifications_user}"
API_KEY="${GRAPHQL_API_KEY:-changeme_api_key_32chars_minimum}"
API_BASE="http://localhost:8085"

# ── CSV path ──────────────────────────────────────────────────────────────────
CSV_PATH="${1:-/Users/clients/Downloads/email_delivery_event_FEB-2026_partial.csv}"

if [[ ! -f "$CSV_PATH" ]]; then
  echo "ERROR: CSV file not found: $CSV_PATH"
  echo "       Usage: $0 [/path/to/file.csv]"
  exit 1
fi

# ── Helpers ───────────────────────────────────────────────────────────────────
green()  { echo -e "\033[0;32m$*\033[0m"; }
yellow() { echo -e "\033[0;33m$*\033[0m"; }
red()    { echo -e "\033[0;31m$*\033[0m"; }
step()   { echo; yellow "▶ $*"; }

# ── 1. Wait for API to be healthy ─────────────────────────────────────────────
step "Waiting for API to be healthy..."
MAX_WAIT=60
ELAPSED=0
until curl -sf "$API_BASE/healthz" > /dev/null 2>&1; do
  if [[ $ELAPSED -ge $MAX_WAIT ]]; then
    red "ERROR: API did not become healthy within ${MAX_WAIT}s."
    red "       Make sure the stack is running: docker compose up -d"
    exit 1
  fi
  echo "  ...waiting (${ELAPSED}s)"
  sleep 3
  ELAPSED=$((ELAPSED + 3))
done
green "  API is healthy."

# ── 2. Load SQL seed (reference data) ────────────────────────────────────────
step "Loading SQL seed data into PostgreSQL..."
docker compose -f "$PROJECT_ROOT/docker-compose.yml" exec -T postgres \
  psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
  < "$SCRIPT_DIR/seed.sql"
green "  SQL seed complete."

# ── 3. Import CSV ─────────────────────────────────────────────────────────────
CSV_BYTES=$(wc -c < "$CSV_PATH" | tr -d ' ')
CSV_MB=$(echo "scale=1; $CSV_BYTES / 1048576" | bc)
step "Importing CSV: $CSV_PATH (${CSV_MB} MB)..."
echo "  This may take several minutes for large files."
echo "  Batch size: 1 000 rows per DB transaction."

RESPONSE=$(curl -sf \
  -X POST \
  -H "x-vtp-principal: $API_KEY" \
  -F "file=@$CSV_PATH;type=text/csv" \
  "$API_BASE/api/import/email-delivery-events")

INSERTED=$(echo "$RESPONSE" | grep -o '"inserted":[0-9]*' | grep -o '[0-9]*')
UPDATED=$(echo  "$RESPONSE" | grep -o '"updated":[0-9]*'  | grep -o '[0-9]*')
FAILED=$(echo   "$RESPONSE" | grep -o '"failed":[0-9]*'   | grep -o '[0-9]*')

green "  Import complete:"
echo  "    inserted : $INSERTED"
echo  "    updated  : $UPDATED"
echo  "    failed   : $FAILED"

if [[ "${FAILED:-0}" -gt 0 ]]; then
  yellow "  Warning: $FAILED rows failed. Full response:"
  echo "$RESPONSE" | python3 -m json.tool 2>/dev/null || echo "$RESPONSE"
fi

# ── Summary ───────────────────────────────────────────────────────────────────
echo
green "═══════════════════════════════════════════════════════"
green " Seed complete. Sample queries you can now run:"
green "═══════════════════════════════════════════════════════"
cat <<'EOF'

# List all notifications
curl -s -X POST http://localhost:8085/graphql \
  -H "x-vtp-principal: $GRAPHQL_API_KEY" \
  -H "Content-Type: application/json" \
  -d '{"query":"{ notifications { notificationId subject status createdAt } }"}'

# List sending identities
curl -s -X POST http://localhost:8085/graphql \
  -H "x-vtp-principal: $GRAPHQL_API_KEY" \
  -H "Content-Type: application/json" \
  -d '{"query":"{ sendingIdentities { sendingIdentityId type address verificationStatus } }"}'

# Email delivery events for a specific message
curl -s -X POST http://localhost:8085/graphql \
  -H "x-vtp-principal: $GRAPHQL_API_KEY" \
  -H "Content-Type: application/json" \
  -d '{"query":"{ emailDeliveryEvents(emailMessageId: \"3d7fb1a9-e393-431e-a235-9a43912788c6\") { eventType eventTime bounceType } }"}'

EOF
