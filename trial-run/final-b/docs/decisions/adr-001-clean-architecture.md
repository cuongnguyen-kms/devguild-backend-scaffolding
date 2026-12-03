# ADR-001: Clean Architecture

## Status

Accepted.

## Context

The service needs a structure that keeps business rules free of framework and database code, and that a new developer can extend by copying one sample feature (choice `A01 = "Clean Architecture"`).

## Decision

Use four layers: Domain, Application, Infrastructure and Api. Domain references nothing. Application references Domain. Infrastructure references Application and Domain. Api references Application and Domain, and Infrastructure for the composition root only.

## Consequences

1. Business rules are tested without a database or a web server.
2. A change of database or cloud provider touches Infrastructure only.
3. There are more projects and more files per feature than in a layered design with one project.

## Alternatives rejected

1. Layered architecture in folders of one project: dependency directions are not enforced by the compiler.
2. Vertical slices: harder to apply one set of cross-cutting rules to every feature at this stage.
