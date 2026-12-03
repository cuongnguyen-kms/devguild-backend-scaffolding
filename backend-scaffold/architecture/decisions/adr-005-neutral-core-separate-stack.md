# ADR-005: Language-neutral core with separate stack folders

## Status

Accepted

## Context

The team rule says every instruction is language-neutral and language details live in clearly separated sections. The first supported stack is C# / .NET.

## Decision

1. Write `architecture.md` and these decision records without language-specific terms.
2. Put language and tool details in a stack folder under `backend-scaffold/standard/`, for example `stack-dotnet/`.
3. Label any example in the core as an example.
4. Add a later language as a sibling stack folder.

## Consequences

Positive:

- A new language needs a new stack folder only.
- The core stays valid for every language.

Negative:

- The reader must open two places to scaffold a full backend.
- Examples in the core must stay generic.

## Alternatives Considered

### Alternative 1: Mix language details into the core

Description: Write the .NET names directly in the architecture guide.

Pros:

- One place to read.

Cons:

- Breaks the team rule and blocks other languages.

### Alternative 2: Empty templates for other stacks

Description: Ship stack templates with no content.

Pros:

- Shows where a new stack goes.

Cons:

- Gives no verified path to a running backend.
