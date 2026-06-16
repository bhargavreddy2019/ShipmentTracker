# ShipmentTracker

A focused backend service for reliable shipment event ingestion and state tracking.
Built with .NET 8, Clean Architecture, MediatR, EF Core + SQLite.

---

## Quick Start

### Prerequisites
- .NET 8 SDK
- Visual Studio 2022

### Run the project
1. Open `ShipmentTracker.sln` in Visual Studio
2. Set `ShipmentTracker.WebApi` as startup project
3. Press F5
4. Swagger UI opens at `https://localhost:{port}/swagger`

Database is created automatically on first run.

### Run tests
- Press Ctrl+R, A in Visual Studio
- All 32 tests should pass

---

## API Reference

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/shipment-events` | Ingest a courier event |
| GET | `/shipments/{shipmentId}` | Current state of a shipment |
| GET | `/shipments/{shipmentId}/events` | Full event history |
| GET | `/health` | Health check |

### POST /shipment-events — Request Body

```json
{
  "eventId": "evt-123",
  "partner": "dhl",
  "shipmentId": "ship-456",
  "status": "IN_TRANSIT",
  "occurredAt": "2026-03-10T12:00:00Z",
  "receivedAt": "2026-03-10T12:00:05Z",
  "location": "Amsterdam"
}
```

- `eventId` is optional — for partners that cannot provide a stable eventId,
  deduplication falls back to content hashing
- `receivedAt` is optional — defaults to server time

### Responses

| Code | Meaning |
|------|---------|
| 200 | Event accepted |
| 409 | Duplicate event — still persisted for audit |
| 400 | Validation failed |
| 404 | Shipment not found |

---

## Problem Framing

The client receives shipment events from courier webhooks. The hard problem
is not storing events — it is producing a reliable current state view when:

- Duplicates arrive (same event sent twice or more)
- Out-of-order events arrive (older event arrives after newer one processed)
- Conflicting updates arrive (two events describe same moment differently)

I framed this as two separate concerns:

1. **Event store** — every received event is persisted, including duplicates
   with a rejection reason. This is the immutable audit trail.
2. **Shipment state** — a separate derived record holding the current resolved
   status. Updated only from accepted events using OccurredAt as the
   authoritative ordering key.

Scoped out: auth, multi-tenancy, event streaming, front-end.

---

## Assumptions

1. `occurredAt` is the authoritative physical timestamp used for ordering.
   `receivedAt` is for audit only.
2. Current status = the accepted event with the latest `occurredAt`.
3. Out-of-order events are accepted for history but do not regress state.
4. Conflicting updates at the same `occurredAt` resolved by first-received wins.
5. SQLite is appropriate for this assessment. Production would use PostgreSQL.

---

## Data Integrity Rules

### 1. Duplicate Events
An event is a duplicate if:
- (a) `eventId` is present AND already accepted from the same partner, OR
- (b) Content hash (partner + shipmentId + status + occurredAt + location)
  matches an already-accepted event

`receivedAt` is excluded from the hash so that resending the same event
with a different `receivedAt` is still detected as a duplicate.

All duplicates are persisted with `isAccepted: false` and a `rejectionReason`.
HTTP 409 is returned.

### 2. Out-of-Order Events
An event is out-of-order if `occurredAt < currentShipment.CurrentStatusOccurredAt`.

The event is accepted and added to history. Current status does NOT change.
`AcceptedEventCount` increments. `stateNote` is set explaining the situation.

### 3. Conflicting Updates (same occurredAt, different status)
First-received wins. A second event at the same `occurredAt` is accepted
for history but does not change state. Simple, deterministic, debuggable.

---

## Change Request Analysis

**Requirement:** A new courier partner cannot provide a stable `eventId`.
They resend the same update multiple times with different `receivedAt` values.

### What changed
Added explanatory comment to `ContentHashService` making the intentional
exclusion of `receivedAt` explicit.

### What stayed the same
- Deduplication handler: already conditionally skips `ExternalEventId` check
  when `EventId` is null, falling through to content-hash check
- `ContentHashService`: already excluded `receivedAt` from the hash by design
- `ShipmentEvent` entity: `ExternalEventId` was already nullable
- Database schema: no migration needed

### The original design absorbed this change completely.

### What would still need handling in production
1. Hash collision monitoring — alert if same hash produced by different events
2. Per-partner deduplication configuration
3. Clock skew handling if `occurredAt` is also unreliable

---

## Known Limitations

- SQLite not suitable for high-concurrency production workloads
- No authentication on endpoints
- No pagination on event history endpoint
- Migrations run on startup — needs pre-deployment step in production CI/CD

---

## Project Structure

```
src/
  ShipmentTracker.Domain/          # Entities, Enums, Interfaces, Exceptions
  ShipmentTracker.Application/     # Commands, Queries, DTOs, Validators
  ShipmentTracker.Infrastructure/  # EF Core, Repositories, ContentHashService
  ShipmentTracker.WebApi/          # Controllers, Middleware, Program.cs

tests/
  ShipmentTracker.UnitTests/       # Domain + Application unit tests (Moq, xUnit)
  ShipmentTracker.IntegrationTests/ # Full HTTP tests (WebApplicationFactory)

docs/
  README.md
  ADR-001-state-resolution.md
  ADR-002-deduplication-strategy.md
  AI-development-process.md
```