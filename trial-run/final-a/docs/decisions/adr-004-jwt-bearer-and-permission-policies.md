# ADR-004: JWT bearer authentication and permission policies

## Status

Accepted

## Context

Choices I01 ("Pluggable JWT / OIDC") and I02 ("Permission / policy-based") apply. Shop staff use the API, and the identity provider is chosen per deployment. Data sensitivity is Internal (SEC02).

## Decision

1. Authentication uses JWT bearer tokens. The authority and the audience come from configuration (`Authentication:Authority`, `Authentication:Audience`). Production must supply a concrete authority.
2. Every endpoint requires an authenticated user by default (fallback policy). Health checks, the OpenAPI document and the development token endpoint opt out.
3. Each permission is a constant in the `Permissions` class, with one policy per permission. Handlers check ownership. Another user's resource returns 404.
4. In Development a local token endpoint (`POST /dev/token`) issues tokens signed with a key created at process start. The endpoint is not mapped outside Development.

## Consequences

Positive:

- Any OIDC provider fits without code changes.
- Deny by default.

Negative:

- A deployment that forgets the authority does not start. This is intended.

## Alternatives Considered

### Alternative 1: Built-in user store

Description: ASP.NET Core Identity.

Pros:

- No external provider.

Cons:

- The service would own passwords and user data.

### Alternative 2: Role-based authorization

Description: Roles in the token.

Pros:

- Simpler to explain.

Cons:

- Coarser than permissions.
