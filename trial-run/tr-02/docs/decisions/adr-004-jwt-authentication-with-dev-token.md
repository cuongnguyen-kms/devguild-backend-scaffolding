# ADR-004: JWT authentication with a development token

Status: accepted

## Context

Choices I01 ("Pluggable JWT / OIDC (provider chosen per deployment)") and I02 ("Permission / policy-based").

## Decision

Validate JWT bearer tokens. The authority and audience come from the `Authentication` settings. Every endpoint requires an authenticated user by default. One policy exists per permission. In Development only, `POST /dev/token` issues tokens signed with a key created at process start.

## Consequences

- Production needs a concrete `Authentication:Authority`. Startup fails without one.
- A development token is invalid after a restart.

## Alternatives considered

- A built-in user store: more code, and the provider is not yet chosen.
