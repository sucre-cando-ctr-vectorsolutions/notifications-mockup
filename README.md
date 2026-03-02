# Notifications Mockup — GraphQL + PostgreSQL API

A **schema-first** GraphQL service implemented in .NET 8 / ASP.NET Core, backed by PostgreSQL. The GraphQL schema lives in `data/schema.gql` and is the single source of truth.

---

## Quick Start

### 1 — Prerequisites

- Docker ≥ 24 with the Compose plugin (`docker compose version`)
- (Optional, for local development) .NET 8 SDK

### 2 — Create `.env`

```bash
cp .env.example .env
# Edit .env and set a real GRAPHQL_API_KEY value
```

### 3 — Build and run

```bash
docker compose up --build
```

The API starts on **http://localhost:8080**.

| Endpoint | Description |
|---|---|
| `POST /graphql` | GraphQL API (requires `x-vtp-principal` header) |
| `POST /api/import/email-delivery-events` | CSV bulk import (requires `x-vtp-principal` header) |
| `GET /healthz` | Liveness probe (no auth required) |

---

## Authentication

**Every** request to `/graphql` and `/api/import/*` must include:

```
x-vtp-principal: <GRAPHQL_API_KEY from .env>
```

Missing or invalid key → `401 Unauthorized`.

---

## GraphQL Examples

### Query: email delivery events

```bash
GRAPHQL_API_KEY=changeme_api_key_32chars_minimum

curl -s -X POST http://localhost:8080/graphql \
  -H "content-type: application/json" \
  -H "x-vtp-principal: $GRAPHQL_API_KEY" \
  -d '{
    "query": "query($id: ID!) { emailDeliveryEvents(emailMessageId: $id) { emailDeliveryEventId eventType eventTime applicationId } }",
    "variables": { "id": "00000000-0000-0000-0000-000000000001" }
  }' | jq .
```

### Query: notifications with filter

```bash
curl -s -X POST http://localhost:8080/graphql \
  -H "content-type: application/json" \
  -H "x-vtp-principal: $GRAPHQL_API_KEY" \
  -d '{
    "query": "query { notifications(filter: { limit: 10, orderBy: CREATED_AT, orderDirection: DESC }) { notificationId status createdAt } }"
  }' | jq .
```

### Mutation: createSendingIdentity

```bash
curl -s -X POST http://localhost:8080/graphql \
  -H "content-type: application/json" \
  -H "x-vtp-principal: $GRAPHQL_API_KEY" \
  -d '{
    "query": "mutation($input: SendingIdentityInput!) { createSendingIdentity(input: $input) { ... on SendingIdentity { sendingIdentityId address verificationStatus } ... on SendNotificationError { message errorCode } } }",
    "variables": {
      "input": {
        "applicationId": "00000000-0000-0000-0000-000000000001",
        "type": "EMAIL",
        "address": "noreply@example.com",
        "displayName": "Example Notifications"
      }
    }
  }' | jq .
```

### JavaScript fetch (exact shape from spec)

```js
const GRAPHQL_ENDPOINT = "http://localhost:8080/graphql";
const GRAPHQL_API_KEY  = "changeme_api_key_32chars_minimum";

const resp = await fetch(GRAPHQL_ENDPOINT, {
  method: "POST",
  headers: {
    "content-type": "application/json",
    "x-vtp-principal": GRAPHQL_API_KEY
  },
  body: JSON.stringify({ query, variables })
});
const data = await resp.json();
```

---

## CSV Import

Upload a CSV file to bulk-import `EmailDeliveryEvent` records:

```bash
curl -s -X POST http://localhost:8080/api/import/email-delivery-events \
  -H "x-vtp-principal: $GRAPHQL_API_KEY" \
  -F "file=@data/sample.csv" | jq .
```

**Response:**

```json
{
  "inserted": 42,
  "updated": 3,
  "failed": 0,
  "errors": []
}
```

### CSV column mapping

| CSV column | DB column | Notes |
|---|---|---|
| `email_delivery_event_id` | `email_delivery_event_id` | UUID, required, PK |
| `email_message_id` | `email_message_id` | UUID, nullable |
| `event_time` | `event_time` | No-TZ timestamp → stored as UTC `timestamptz` |
| `event_type` | `event_type` | String or integer ordinal (0=SUBMITTED … 8=ERROR). Raw value stored in `event_type_raw` for debugging. |
| `application_id` | `application_id` | UUID, required |
| `create_datetime` | `create_datetime` | Includes TZ offset (e.g. `-0500`) → stored as `timestamptz`. **Not exposed in GraphQL** (audit field only). |

Upsert behaviour: if `email_delivery_event_id` already exists the row is updated; otherwise inserted. The entire import runs in a single transaction.

---

## Database

### Schema

Tables are in snake_case. Key indexes:

- `ix_email_delivery_events_application_id`
- `ix_email_delivery_events_email_message_id`

### Migrations

EF Core migrations run automatically on API startup (`db.Database.MigrateAsync()`).

To generate a **new** migration after changing entities:

```bash
cd src/Api
dotnet ef migrations add <MigrationName> \
  --project ../Infrastructure \
  --startup-project . \
  --output-dir Data/Migrations
```

To apply manually:

```bash
dotnet ef database update \
  --project src/Infrastructure \
  --startup-project src/Api
```

---

## Project Structure

```
notifications-mockup/
├── data/
│   └── schema.gql              # GraphQL SDL — source of truth
├── src/
│   ├── Api/                    # ASP.NET Core host
│   │   ├── Program.cs
│   │   ├── Middleware/ApiKeyMiddleware.cs
│   │   ├── GraphQL/
│   │   │   ├── Query.cs        # [ExtendObjectType("Query")] resolvers
│   │   │   ├── Mutation.cs     # [ExtendObjectType("Mutation")] resolvers
│   │   │   └── Scalars/DateTimeOffsetType.cs
│   │   └── Controllers/ImportController.cs
│   ├── Application/            # Interfaces, DTOs, inputs, enums
│   │   ├── Interfaces/
│   │   ├── Inputs/
│   │   ├── Models/
│   │   └── Services/           # Service interfaces
│   └── Infrastructure/         # EF Core, services, CSV parsing
│       ├── Data/
│       │   ├── AppDbContext.cs
│       │   └── Migrations/
│       ├── Entities/
│       └── Services/           # Service implementations
├── tests/
│   └── IntegrationTests/
├── .env.example
├── docker-compose.yml
├── Dockerfile
└── README.md
```

---

## Architecture Notes

| Decision | Rationale |
|---|---|
| **SDL-first GraphQL** | `schema.gql` is loaded by HotChocolate via `AddDocumentFromFile`. C# resolver classes extend the SDL types via `[ExtendObjectType]`. `BindRuntimeType` connects SDL named types to .NET classes. |
| **`DateTime` scalar → `DateTimeOffset`** | `DateTimeOffsetType` serialises ISO-8601 with timezone; all DB columns are `timestamptz`. |
| **Enum stored as text** | `.HasConversion<string>()` in EF Core — readable in DB, no magic integer mapping. |
| **`event_time` assumed UTC** | CSV has no timezone info; stored as UTC `timestamptz`. Documented above. |
| **`create_datetime` DB-only** | Audit field from CSV. Not in schema.gql, not exposed in GraphQL. |
| **Upsert = read-then-write** | Loads existing IDs in one query, then updates/inserts within a transaction. |
| **Auto-migrate** | `MigrateAsync()` on startup; suitable for Docker dev. For production, run as a pre-deploy step. |

---

## Running Tests

```bash
# Requires Docker (Testcontainers spins up a throwaway Postgres)
dotnet test tests/IntegrationTests
```

---

## Stopping and Cleaning Up

```bash
docker compose down          # stop containers
docker compose down -v       # stop + remove postgres volume
```
