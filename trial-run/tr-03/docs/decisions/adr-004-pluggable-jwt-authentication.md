# ADR-004: Pluggable JWT authentication

## Context

Choices I01 (pluggable JWT / OIDC) and I02 (permission-based authorization).

## Decision

Validate JWT bearer tokens against `Authentication:Authority` and `Authentication:Audience`. Every endpoint requires an authenticated user by default, and each permission has one policy. In Development, a local signing key and a development token endpoint replace the remote authority.

## Consequences

Any OIDC provider fits. Production must set a concrete provider.
