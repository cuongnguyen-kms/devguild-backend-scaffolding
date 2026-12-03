# ADR-001: Clean Architecture with four layers

## Context

The service needs a structure that keeps business rules free of framework and database code.

## Decision

Use Domain, Application, Infrastructure and Api projects (choice A01 = "Clean Architecture"). Dependencies point inward. One composition root in Api wires Application interfaces to Infrastructure.

## Consequences

Business rules are testable without a database. Each feature touches four projects.
