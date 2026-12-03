# RULE-011: Build and Delivery

Checklist items: DEL-01, DEL-02, DEL-05, SEC-08
Conditions: per item, see the table

## Purpose

Give developers a reproducible local environment, build a safe container image, document the project and scan dependencies and secrets in CI.

## Conditions per item

| Item | Condition |
|---|---|
| DEL-01 | Always |
| DEL-02 | DEV03 is not "None" |
| DEL-05 | Always |
| SEC-08 | Always |

## Rules

1. RULE-011#1 One command starts all selected local dependencies (DEV01). (DEL-01)
2. RULE-011#2 Only services selected in the project choices are started. (DEL-01)
3. RULE-011#3 A new developer runs the API using only the README. (DEL-01)
4. RULE-011#4 CI builds the container image (DEV03) only after the build and tests pass. (DEL-02)
5. RULE-011#5 The image is multi-stage, uses a minimal pinned base image, runs as a non-root user and holds no secrets. (DEL-02)
6. RULE-011#6 A build-context ignore file exists. (DEL-02)
7. RULE-011#7 The image is tagged with the commit SHA. (DEL-02)
8. RULE-011#8 The README has: prerequisites, run, test, configuration table and project structure. (DEL-05)
9. RULE-011#9 An architecture document holds a diagram and the key decisions as decision records. (DEL-05)
10. RULE-011#10 CI checks dependencies for known vulnerabilities and the repository for leaked secrets. (SEC-08)
11. RULE-011#11 A High or Critical finding fails the build. (SEC-08)
12. RULE-011#12 Automated dependency updates run on a schedule. (SEC-08)

## How to verify

- DEL-01 (MUST): a new developer runs the API using only the README.
- DEL-02 (MUST): CI produces a tagged image, and the container runs as non-root.
- DEL-05 (MUST): the README steps work on a clean machine.
- SEC-08 (MUST): CI fails on a known vulnerable dependency.

## Baseline profile

- DEV01 = "Docker Compose". Alternatives: Aspire-style orchestration; Dev Containers; Local services (no containers).
- DEV03 = "Dockerfile (multi-stage)". Alternatives: Buildpacks / Jib; None (then DEL-02 does not apply).
