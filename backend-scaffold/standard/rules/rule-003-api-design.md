# RULE-003: API Design

Checklist items: API-01, API-02, API-03, API-09, API-14, API-15, API-16
Conditions: per item, see the table

## Purpose

Define the sample resource, versioning, documentation, collection behaviour, resource naming, method and status code use, and the contract-first option.

## Conditions per item

| Item | Condition |
|---|---|
| API-01 | Always |
| API-02 | Always |
| API-03 | API01 = "REST" or API01 = "REST + gRPC" |
| API-09 | API07.PAG = "Yes" or API07.FLT = "Yes" |
| API-14 | API01 = "REST" or API01 = "REST + gRPC" |
| API-15 | API01 = "REST" or API01 = "REST + gRPC" |
| API-16 | (API01 = "REST" or API01 = "REST + gRPC") and API09 = "Contract-first (OpenAPI spec written first)" |

## Rules

1. RULE-003#1 One complete resource (the first module in A02) offers Create, Get by ID, List, Update and Delete. (API-01)
2. RULE-003#2 Each operation passes through every layer and has tests. (API-01)
3. RULE-003#3 The sample resource is the reference pattern for all later features. (API-01)
4. RULE-003#4 Versioning follows API02. (API-02)
5. RULE-003#5 Responses report the API version. (API-02)
6. RULE-003#6 When a version is marked deprecated, its responses carry Deprecation and Sunset headers. When no version is deprecated, nothing is built or checked for them. (API-02)
7. RULE-003#7 One OpenAPI document exists per API version, as chosen in API05. (API-03)
8. RULE-003#8 Each document declares the security scheme and the error responses. (API-03)
9. RULE-003#9 The documentation page offers a version selector and lists every endpoint of each version. (API-03)
10. RULE-003#10 The documentation page is disabled in Production unless approved. (API-03)
11. RULE-003#11 Collection endpoints page with the style chosen in API08, a default page size of 20 and a maximum of 100. (API-09)
12. RULE-003#12 Collection results have a stable order, with the ID as the tie-break. (API-09)
13. RULE-003#13 Filter and sort fields are allow-listed. An unknown field returns 400. A page size above the maximum returns 400. (API-09)
14. RULE-003#14 Resources are plural nouns in the naming style of API10. (API-14)
15. RULE-003#15 Nesting is used only for real ownership and goes at most 2 levels deep. (API-14)
16. RULE-003#16 Paths contain no verbs, except an explicit action that is not CRUD. (API-14)
17. RULE-003#17 IDs go in the path and filters go in the query string. (API-14)
18. RULE-003#18 GET and HEAD are safe. PUT and DELETE are idempotent. PATCH updates part of a resource. (API-15)
19. RULE-003#19 Success codes follow this table: GET list 200; GET by ID 200 or 404; POST 201 with a Location header, or 400, 409; PUT 200 or 204, or 404, 409, 412; PATCH 200 or 204, or 404, 409; DELETE 204 or 404; accepted asynchronous job 202 with a Location header. (API-15)
20. RULE-003#20 No response returns 200 with an error in the body. (API-15)
21. RULE-003#21 A 405 response includes an Allow header. (API-15)
22. RULE-003#22 Error bodies use the format in RULE-004. (API-15)
23. RULE-003#23 The OpenAPI specification is written first, kept in the repository, and reviewed like code. (API-16)
24. RULE-003#24 Server interfaces and request or response types are generated from the specification. (API-16)
25. RULE-003#25 The success envelope and the error format are shared schemas that every operation reuses. (API-16)
26. RULE-003#26 CI fails when the implemented API and the specification differ. (API-16)

## How to verify

- API-01 (MUST): all five operations pass integration tests.
- API-02 (MUST): the versioned path works and the response carries the supported-versions header.
- API-03 (MUST): the documentation page lists every endpoint of each version.
- API-09 (MUST): tests cover the maximum page size and an unknown sort field.
- API-14 (MUST): a route review of the OpenAPI document finds no verbs, only plural nouns and one naming style.
- API-15 (MUST): integration tests assert the status code and the Location header for every sample CRUD operation.
- API-16 (MUST): changing an endpoint without updating the specification fails CI.

## Baseline profile

- API01 = "REST". Alternatives: GraphQL; gRPC; REST + gRPC; Other. With GraphQL or gRPC alone, API-03, API-14, API-15 and API-16 do not apply.
- API02 = "URL path (/api/v1)". Alternatives: Header; Query parameter; Media type.
- API05 = "OpenAPI + Swagger UI". Alternatives: OpenAPI + Scalar / ReDoc; OpenAPI + generated clients.
- API07.PAG = "Yes", API07.FLT = "Yes", API08 = "Offset (page / pageSize)". Alternatives for API08: Cursor / keyset; Both.
- API09 = "Code-first (OpenAPI generated from code)", so API-16 does not apply at baseline. Alternative: Contract-first.
- API10 = "kebab-case". Alternatives: camelCase; snake_case.
