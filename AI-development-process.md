# Development Process Note — AI Tool Usage

## Tools Used

**Claude (claude.ai)** — primary AI assistant throughout the implementation.

---

## What AI Produced

1. **Project scaffolding** — solution structure, csproj references, EF Core
   configuration, MediatR handler wire-up, FluentValidation setup.

2. **Test case structure** — suggested test matrix covering happy path,
   duplicate, out-of-order, and conflict scenarios.

3. **ContentHashService** — SHA-256 implementation. Correct and straightforward.

4. **Controller and middleware boilerplate** — standard patterns accepted
   with minor adjustments.

---

## Where I Overrode or Rejected AI Suggestions

### 1. In-memory deduplication cache

**AI suggested:** Use a concurrent dictionary or Redis cache of recent
eventIds for fast deduplication, citing performance benefits.

**I rejected this because:** The service must survive restarts. A service
that forgets its deduplication state after a restart would re-accept events
it already processed. This is a correctness failure, not a performance issue.

**What I did instead:** Database-backed deduplication with indexed queries.
Slightly slower per-request but correct after restart or failover.

### 2. Silent duplicate dropping

**AI initially produced code that returned 200 OK for duplicates and did
not persist the rejected event.**

**I rejected this because:** The brief explicitly requires an audit trail.
If we don't store rejected events we cannot distinguish "received and rejected"
from "never received." The difference matters enormously for support.

**What I did instead:** All events including duplicates are persisted with
`IsAccepted = false` and a `RejectionReason`. HTTP 409 returned to caller.

### 3. Including receivedAt in the content hash

**AI initially included `receivedAt` in the content hash computation.**

**I corrected this immediately.** The entire point of content-hash dedup
for unstable-eventId partners is to detect the same physical event resent
with a different `receivedAt`. Including it defeats the purpose entirely.

**My design decision:** Hash = SHA-256 over (partner, shipmentId, status,
occurredAt, location). ReceivedAt excluded by design, documented in code
and ADR-002.

### 4. Last-received-wins state resolution

**AI initially suggested tracking state by most-recently-ingested event.**

**I rejected this.** Out-of-order webhook delivery is normal. A delayed
LABEL_CREATED arriving after DELIVERED should not regress status.
Physical time (occurredAt) is the correct ordering key.

---

## Where AI Helped Most

- Boilerplate and standard pattern implementation
- Identifying edge cases to test (though I added the receivedAt exclusion
  test myself as AI had not included it)
- FluentValidation and MediatR pipeline setup
- EF Core entity configuration syntax

---

## Summary

AI was most valuable for: boilerplate, syntax, standard patterns.
AI needed correction on: state resolution ordering, audit trail completeness,
restart correctness, and the receivedAt exclusion from content hash.

All AI errors were caught before final code by reasoning about requirements
rather than accepting output at face value.