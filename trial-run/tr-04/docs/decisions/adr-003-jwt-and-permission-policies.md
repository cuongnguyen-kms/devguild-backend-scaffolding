# ADR-003: JWT bearer authentication with permission policies

## Context

The identity provider is chosen per deployment.

## Decision

Use JWT bearer authentication with the authority and audience from configuration (I01). Authorize with one policy per permission claim (I02). Every endpoint requires an authenticated user by default. A development token endpoint exists in Development only.

## Consequences

Any OIDC provider fits. Production must set `Authentication:Authority`, or startup fails.
