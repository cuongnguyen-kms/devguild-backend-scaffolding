# ADR-006: Idempotency records in the database

Status: accepted

## Context

Choice API07.IDEM = "Yes". Creating a resource must be safe to retry.

## Decision

The `Idempotency-Key` header is honoured on the create endpoint. A record `{user}:{key}` holds the SHA-256 hash of method, path and body, a state (`InProgress` or `Completed`) and the stored response. Records expire after 24 hours and a background job removes them. A failed request deletes its record.

## Consequences

- A replay returns the stored response. The same key with another body returns 422. A request that finds the same key still in progress returns 409.
- The key is scoped to the calling user.

## Alternatives considered

- An in-memory store: no extra table, but it fails with more than one instance.
