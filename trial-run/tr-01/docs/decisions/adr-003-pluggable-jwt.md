# ADR-003: Pluggable JWT bearer authentication

## Context

I01 is pluggable JWT / OIDC with the provider chosen per deployment. I02 is permission / policy-based.

## Decision

Use ASP.NET Core JWT bearer authentication. `Authentication:Authority` and `Authentication:Audience` come from configuration. Every endpoint requires an authenticated user by default. Permissions are constants in `Permissions`, one policy each. In Development a `/dev/token` endpoint issues tokens signed with a per-process key.

## Consequences

- Production must set a real OIDC authority.
- Another user's product returns 404, so its existence is not revealed.

## Alternatives rejected

- Built-in user store: the shops already use an identity provider per deployment.
- Role-based authorization: roles change per shop; permissions stay stable.
