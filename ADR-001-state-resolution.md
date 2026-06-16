# ADR-001: State Resolution Strategy — Last OccurredAt Wins

**Date:** 2026-06-16
**Status:** Accepted

---

## Context

When multiple events arrive for the same shipment — potentially out-of-order —
the service must determine what the current status is.

Two plausible strategies:
1. **Last-received wins** — most recently ingested event determines state
2. **Last-occurredAt wins** — event with latest physical timestamp determines state

---

## Decision

Use `occurredAt` as the sole ordering key for state resolution.

Current status = accepted event with the latest `occurredAt`.
Ties broken by not changing status (first-wins on equal timestamps).

Out-of-order events are accepted into history but do not change current status.

---

## Alternatives Considered

### Last-received wins
Simplest to implement. No ordering logic required.

**Rejected because:** Courier webhooks routinely arrive late or are re-delivered.
A DELIVERED event with a delayed webhook could arrive after a RETURNED event,
incorrectly regressing status to DELIVERED. This produces a wrong current state
that is difficult to diagnose.

### Event sourcing with full replay
Maintain a complete ordered log and rebuild state by replaying events.

**Rejected because:** Adds significant complexity without meaningful benefit
for this problem size. The Shipment entity already holds derived state updated
incrementally — same correctness with less machinery.

### Courier-supplied sequence numbers
Use partner sequence numbers instead of timestamps.

**Rejected because:** Not all partners provide sequence numbers. Would need
per-partner handling. Brief specifically calls out inconsistent data quality.

---

## Consequences

**Positive:**
- Current state correctly reflects physical reality regardless of network delays
- Out-of-order events preserved in history without polluting current state
- Simple testable rule: a single DateTimeOffset comparison

**Negative / Risks:**
- If courier provides wrong `occurredAt` (clock skew), state resolution is wrong
- Tie resolution (same `occurredAt`) is arbitrary — first-received wins
  This is documented and monitored