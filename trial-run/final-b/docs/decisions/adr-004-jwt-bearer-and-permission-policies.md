# ADR-004: JWT bearer authentication and permission policies

## Status

Accepted.

## Context

Choices `I01 = "Pluggable JWT / OIDC (provider chosen per deployment)"` and `I02 = "Permission / policy-based"`. The identity provider is not known yet.

## Decision

Validate JWT bearer tokens against the `Authentication:Authority` and `Authentication:Audience` settings, so any OIDC provider can be plugged in. Require an authenticated user for every endpoint by default. Name each permission as a constant (`products:read`, `products:write`, `products:delete`) and register one policy per permission. In Development only, a `/dev/token` endpoint issues tokens signed with a key that exists for one process run.

## Consequences

1. A deployment must set `Authentication:Authority`. An empty value stops startup.
2. A resource of another user returns 404, not 403.
3. The development token endpoint is mapped only in Development.

## Alternatives rejected

1. A built-in user store: the team does not want to own passwords.
2. Role-based checks: coarser than the permissions the endpoints need.
