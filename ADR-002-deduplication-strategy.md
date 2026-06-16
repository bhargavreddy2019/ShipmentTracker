# ADR-002: Two-Tier Deduplication — EventId Primary, Content Hash Fallback

**Date:** 2026-06-16
**Status:** Accepted

---

## Context

The service must detect duplicate events. Duplicates arrive for two reasons:

1. **Network re-delivery:** Webhooks are at-least-once. Same event may arrive
   multiple times with identical `eventId`.
2. **Unstable-eventId partners:** Some partners cannot provide a stable `eventId`.
   They resend the same update with different `receivedAt` values.

A single deduplication strategy cannot optimally handle both cases.

---

## Decision

Implement two-tier deduplication:

**Tier 1 — EventId check (primary):**
If `eventId` is present, check whether an accepted event from the same partner
with the same `ExternalEventId` already exists. If yes — duplicate.

**Tier 2 — Content hash check (always applied):**
Compute SHA-256 hash over: partner + shipmentId + status + occurredAt + location
(all normalised). Check whether accepted event with that hash exists.

`receivedAt` is explicitly excluded from the hash. Same physical event resent
with different `receivedAt` produces the same hash — detected as duplicate.

All events including duplicates are persisted with rejection reason for audit.

---

## Alternatives Considered

### EventId-only deduplication
Simple. Works for stable-eventId partners.

**Rejected because:** Does not handle unstable-eventId partners (change request).
Also no safety net if partner reuses eventIds across different physical events.

### Content hash-only deduplication
Handles both partner types uniformly.

**Rejected because:** Hash collisions could suppress legitimate events.
EventId-based dedup is more precise for partners who provide it.

### In-memory deduplication (Redis cache)
Fast lookup.

**Rejected because:** Does not survive service restarts. A restarted service
would re-accept events it previously saw. Database-backed dedup is correct.
Note: AI initially suggested this approach — rejected for restart correctness.

### HTTP Idempotency-Key header
Standard pattern.

**Rejected because:** Only handles exact HTTP replay. Does not address
unstable-eventId scenario where request body differs (different receivedAt).

---

## Consequences

**Positive:**
- Handles both stable and unstable eventId partners in one pipeline
- ReceivedAt exclusion is the precise behaviour for the change request
- Database-backed checks survive restarts
- Indexed lookups are O(log n)
- Complete audit trail — every received event stored

**Negative / Risks:**
- Two database reads per ingest (eventId + hash check)
- Hash collisions could suppress legitimate events — needs monitoring
- Hash normalisation must be applied consistently — ContentHashService
  is the single source of truth