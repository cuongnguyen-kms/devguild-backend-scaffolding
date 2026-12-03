# Acceptance Checklist Index

This file lists all 65 acceptance checklist items. Each item belongs to one area file in this folder. The area file holds the requirement, an example and how to verify the item.

## Columns

| Column | Meaning |
|---|---|
| ID | Item identifier. The prefix names the area (CB, API, SEC, DAT, INT, OBS, TST, DEL, OPS). |
| Area | Area of the item. |
| Level | MUST or SHOULD. |
| Trigger | When the item applies. `Always` means every project. Otherwise the trigger names choice IDs from `../standard/choices.md`. |
| File | Area file that holds the item detail. |

## How to decide which items apply

1. Record the effective answer for every choice (see `../standard/choices.md` and `../standard/defaults-profile.md`).
2. Read the Trigger of an item.
3. If the Trigger is `Always`, the item applies.
4. Otherwise compare the effective answers with the Trigger:
   - `X = "option"` applies when the effective answer of X is exactly that option.
   - `X is not "option"` applies when the effective answer of X is any other option.
   - `X is not "a" and not "b"` applies when the effective answer is neither a nor b.
   - `or` applies when at least one part is true. `and` applies when all parts are true.
5. List every item whose Trigger is satisfied. These are the applicable items.
6. Scaffold and verify every applicable item. Treat a MUST item as required. Treat a SHOULD item as required unless the user waives it in writing.
7. Write one row per applicable item in the compliance report (see `compliance-report-template.md`).
8. Items whose Trigger is not satisfied are not applicable. They need no row.

## When a check cannot run as written

1. No CI system is available. This applies to every "How to verify" step that names CI (CB-06, SEC-08, TST-02, TST-03 and others). The item is `Done` when both hold: the pipeline file exists and holds the step, and the same command passes in a local run. Write `local run` and the command in the Tests column, and say which of the two you checked. When the pipeline file is missing, or the command cannot run locally (for example the secret scanner is not installed), the item is `Not done` with that reason.
2. A service the step needs is not available (a container runtime, a database, a cloud account). Do not stop. Record the item as `Not done` with the reason, for example `no container runtime on this machine`.
3. A secret scanner is not installed. Install it with the way the stack file or the scanner's own documentation gives (for the baseline, `gitleaks`). On Windows, a tool installed during the run is on the path of a new shell only: open a new shell, or call the tool by its full path. When it cannot be installed on this machine, record the items that need it as `Not done` with the reason `secret scanner not installed`. Do not replace the scan by reading the files.
4. Tests over a stub service. An HTTP-level test that calls the API with a stub in place of the database or another service counts as evidence only for an item whose "How to verify" step says that a stub is enough. For every other item, a stub test is not evidence: record the item as `Not done` with the reason (for example `needs a database`) until a test runs against the real service. This list settles the items that agents hesitated over. A stub is enough for items whose check reads or writes no stored data: `API-05` (the JSON shape of a success response from an endpoint that needs no data), `API-06` and `API-07` (every error case), `INT-01` (the worker logs a run and stops within the timeout; a sample job that needs no database) and `INT-03` (a fake server). A stub is not enough when the check needs a stored row: `API-15` (each sample CRUD operation with its status code and `Location` header), `SEC-02` and `TST-04` (the 404 case for another user's resource). Record those as `Not done` with the reason `needs a database` when no database ran. For `API-02` the check reads only the `api-supported-versions` header, so a response from any versioned endpoint that carries it is enough, a 400 response included.

## Terms

| Term | Meaning |
|---|---|
| Fresh clone | A copy made with `git clone` of a repository that has at least one commit. When the new project is not yet a repository, run `git init`, add all files and make a first commit, then clone that commit into an empty folder. Verify the README steps in the clone. A clone has no user secrets, because they live outside the project: pass each required secret setting as an environment variable (for example `Database__ConnectionString`) when you run the README steps in the clone. Make the clone in an empty folder that the agent may write to, for example a `.fresh-clone/` folder inside the project, listed in `.git/info/exclude` so that it is never committed; delete it after the check. |
| Clean machine | A machine or container that holds only the prerequisites that the README lists (the runtime, and Docker when the README names it), with no build output, no user secrets and no local settings of the project. A fresh clone on such a machine is the verification. When no second machine exists, a fresh clone in an empty folder with the build output and the local settings files removed counts, and the report says so. |

## Items

| ID | Area | Level | Trigger | File |
|---|---|---|---|---|
| `CB-01` | Codebase setup | MUST | Always | 01-codebase-setup.md |
| `CB-02` | Codebase setup | MUST | Always | 01-codebase-setup.md |
| `CB-03` | Codebase setup | MUST | Always | 01-codebase-setup.md |
| `CB-04` | Codebase setup | MUST | Always | 01-codebase-setup.md |
| `CB-05` | Codebase setup | MUST | Always | 01-codebase-setup.md |
| `CB-06` | Codebase setup | MUST | Always | 01-codebase-setup.md |
| `CB-07` | Codebase setup | MUST | Always | 01-codebase-setup.md |
| `CB-08` | Codebase setup | SHOULD | Always | 01-codebase-setup.md |
| `API-01` | API | MUST | Always | 02-api.md |
| `API-02` | API | MUST | Always | 02-api.md |
| `API-03` | API | MUST | `API01 = "REST"` or `API01 = "REST + gRPC"` | 02-api.md |
| `API-04` | API | MUST | Always | 02-api.md |
| `API-05` | API | MUST | Always | 02-api.md |
| `API-06` | API | MUST | Always | 02-api.md |
| `API-07` | API | MUST | Always | 02-api.md |
| `API-08` | API | MUST | Always | 02-api.md |
| `API-09` | API | MUST | `API07.PAG = "Yes"` or `API07.FLT = "Yes"` | 02-api.md |
| `API-10` | API | MUST | `API07.IDEM = "Yes"` | 02-api.md |
| `API-11` | API | MUST | `API07.RATE = "Yes"` | 02-api.md |
| `API-12` | API | MUST | `API07.CORS = "Yes"` | 02-api.md |
| `API-13` | API | MUST | Always | 02-api.md |
| `API-14` | API | MUST | `API01 = "REST"` or `API01 = "REST + gRPC"` | 02-api.md |
| `API-15` | API | MUST | `API01 = "REST"` or `API01 = "REST + gRPC"` | 02-api.md |
| `API-16` | API | MUST | (`API01 = "REST"` or `API01 = "REST + gRPC"`) and `API09 = "Contract-first (OpenAPI spec written first)"` | 02-api.md |
| `SEC-01` | Security & identity | MUST | `I01` is not "No user login" | 03-security-and-identity.md |
| `SEC-02` | Security & identity | MUST | `I02` is not "None (public API)" | 03-security-and-identity.md |
| `SEC-03` | Security & identity | MUST | `I03` is not "Not needed" | 03-security-and-identity.md |
| `SEC-04` | Security & identity | MUST | Always | 03-security-and-identity.md |
| `SEC-05` | Security & identity | MUST | Always | 03-security-and-identity.md |
| `SEC-06` | Security & identity | MUST | `I04` is not "No" | 03-security-and-identity.md |
| `SEC-07` | Security & identity | MUST | `SEC04 = "Yes"` | 03-security-and-identity.md |
| `SEC-08` | Security & identity | MUST | Always | 03-security-and-identity.md |
| `DAT-01` | Data & persistence | MUST | Always | 04-data-and-persistence.md |
| `DAT-02` | Data & persistence | SHOULD | `D01 = "Provider-neutral (PostgreSQL by default)"` | 04-data-and-persistence.md |
| `DAT-03` | Data & persistence | MUST | Always | 04-data-and-persistence.md |
| `DAT-04` | Data & persistence | MUST | Always | 04-data-and-persistence.md |
| `DAT-05` | Data & persistence | MUST | `D01` is not "MongoDB" and not "DynamoDB" | 04-data-and-persistence.md |
| `DAT-06` | Data & persistence | SHOULD | Always | 04-data-and-persistence.md |
| `INT-01` | Background work & integrations | MUST | `B01` is not "None" | 05-background-work-and-integrations.md |
| `INT-02` | Background work & integrations | MUST | `B02` is not "None" | 05-background-work-and-integrations.md |
| `INT-03` | Background work & integrations | MUST | `B03` is not "None" | 05-background-work-and-integrations.md |
| `INT-04` | Background work & integrations | MUST | `B04` is not "None" | 05-background-work-and-integrations.md |
| `INT-05` | Background work & integrations | MUST | `B05` is not "None" | 05-background-work-and-integrations.md |
| `INT-06` | Background work & integrations | SHOULD | `B06` is not "None" | 05-background-work-and-integrations.md |
| `INT-07` | Background work & integrations | MUST | `B07` is not "None" | 05-background-work-and-integrations.md |
| `INT-08` | Background work & integrations | MUST | `B08` is not "None" | 05-background-work-and-integrations.md |
| `OBS-01` | Observability | MUST | Always | 06-observability.md |
| `OBS-02` | Observability | MUST | Always | 06-observability.md |
| `OBS-03` | Observability | MUST | Always | 06-observability.md |
| `OBS-04` | Observability | MUST | Always | 06-observability.md |
| `OBS-05` | Observability | MUST | `O02` is not "None for now" | 06-observability.md |
| `OBS-06` | Observability | MUST | Always | 06-observability.md |
| `TST-01` | Testing & quality | MUST | `T04.UNIT = "Yes"` | 07-testing-and-quality.md |
| `TST-02` | Testing & quality | MUST | `T05` is not "None" | 07-testing-and-quality.md |
| `TST-03` | Testing & quality | MUST | `T04.INT = "Yes"` | 07-testing-and-quality.md |
| `TST-04` | Testing & quality | MUST | `I02` is not "None (public API)" | 07-testing-and-quality.md |
| `TST-05` | Testing & quality | MUST | `T04.ARCH = "Yes"` | 07-testing-and-quality.md |
| `TST-06` | Testing & quality | SHOULD | `T04.E2E = "Yes"` | 07-testing-and-quality.md |
| `DEL-01` | Build & delivery | MUST | Always | 08-build-and-delivery.md |
| `DEL-02` | Build & delivery | MUST | `DEV03` is not "None" | 08-build-and-delivery.md |
| `DEL-05` | Build & delivery | MUST | Always | 08-build-and-delivery.md |
| `OPS-01` | Production readiness | MUST | `P03` is not "Prototype / proof of concept" | 09-production-readiness.md |
| `OPS-02` | Production readiness | MUST | `P03` is not "Prototype / proof of concept" | 09-production-readiness.md |
| `OPS-03` | Production readiness | SHOULD | `P03` is not "Prototype / proof of concept" | 09-production-readiness.md |
| `OPS-04` | Production readiness | MUST | Always | 09-production-readiness.md |

## Notes

- The IDs `DEL-03` and `DEL-04` do not exist. The numbering skips from `DEL-02` to `DEL-05`. Keep the IDs as listed.
- The integration items INT-01 to INT-08 have no spec of their own. Build every applicable one after SPEC-005 and before the compliance report is written. `specs/index.md` ("Integration items") gives the order, and `05-background-work-and-integrations.md` ("Where the items are built") gives the place of each one.
- The area files 01 to 09 hold the detail of every item listed here. Use this index to decide which items apply and the area file to check each one.
