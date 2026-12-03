# RULE-006: Authentication and Authorization

Checklist items: SEC-01, SEC-02, SEC-03, SEC-06, SEC-07
Conditions: per item, see the table

## Purpose

Identify callers, control what they may do, authenticate trusted services, isolate tenants and record an audit trail.

## Conditions per item

| Item | Condition |
|---|---|
| SEC-01 | I01 is not "No user login" |
| SEC-02 | I02 is not "None (public API)" |
| SEC-03 | I03 is not "Not needed" |
| SEC-06 | I04 is not "No" |
| SEC-07 | SEC04 = "Yes" |

## Rules

1. RULE-006#1 Authentication follows I01. (SEC-01)
2. RULE-006#2 With I01 = "Pluggable JWT / OIDC (provider chosen per deployment)", the token settings (authority, audience) come from configuration, so any OIDC provider fits. Production sets a concrete provider. (SEC-01)
3. RULE-006#3 Every endpoint requires authentication by default. (SEC-01)
4. RULE-006#4 A request with no token, an expired token or a token for another audience returns 401. (SEC-01)
5. RULE-006#5 A development token mechanism exists for local use only. (SEC-01)
6. RULE-006#6 Authorization follows I02. (SEC-02)
7. RULE-006#7 The default policy requires an authenticated user. (SEC-02)
8. RULE-006#8 Permissions are defined as constants in one place, with one policy per permission. (SEC-02)
9. RULE-006#9 Handlers check resource ownership or tenant. (SEC-02)
10. RULE-006#10 A missing permission returns 403. Another user's resource returns 404. (SEC-02)
11. RULE-006#11 Trusted callers authenticate with the mechanism chosen in I03. (SEC-03)
12. RULE-006#12 Service credentials come from the secret store (see RULE-002). (SEC-03)
13. RULE-006#13 Service scopes follow least privilege, each checked by a separate policy. (SEC-03)
14. RULE-006#14 A call without service credentials returns 401. (SEC-03)
15. RULE-006#15 The tenant comes from a validated token claim, never from a client header. (SEC-06)
16. RULE-006#16 Every query, cache key, file path and background job is scoped to the tenant. (SEC-06)
17. RULE-006#17 The service writes an audit event for each create, update and delete, with actor, action, entity, entity ID, time, outcome and correlation ID. (SEC-07)
18. RULE-006#18 The audit event is written in the same transaction as the change. The audit store is append-only. (SEC-07)

## How to verify

- SEC-01 (MUST): no token returns 401, and an expired or wrong-audience token returns 401.
- SEC-02 (MUST): a missing permission returns 403, and another user's resource returns 404.
- SEC-03 (MUST): a call without service credentials returns 401.
- SEC-06 (MUST): tenant A cannot read, update or list tenant B data.
- SEC-07 (MUST): an integration test finds the audit row after an update.

## Baseline profile

- I01 = "Pluggable JWT / OIDC (provider chosen per deployment)". Alternatives: Built-in user store; AWS Cognito; Keycloak; Auth0; Microsoft Entra ID; No user login.
- I02 = "Permission / policy-based". Alternatives: Role-based; Resource-based; Combination; None (public API).
- I03 = "Not needed", so SEC-03 does not apply at baseline. Alternatives: OAuth2 client credentials; API keys; mTLS.
- I04 = "No", so SEC-06 does not apply at baseline. Alternatives: Shared database + tenant column; Schema per tenant; Database per tenant.
- SEC04 = "No", so SEC-07 does not apply at baseline. Alternative: Yes.
