# Claude Code Adapter

This adapter is optional. It adds a command and three skills for Claude Code. It holds no rules of its own. Every rule, choice and default lives in the neutral documents, starting with `backend-scaffold/AGENTS.md`.

## Contents

| File | Role |
|---|---|
| `.claude/commands/setup-backend.md` | Starts a run: read `backend-scaffold/AGENTS.md` and follow its workflow. |
| `.claude/skills/scaffold-backend/SKILL.md` | The scaffold step, by the entry guide. |
| `.claude/skills/verify-backend/SKILL.md` | The verify step and the compliance report, by the entry guide. |
| `.claude/skills/add-feature/SKILL.md` | Adds one more resource to a scaffolded backend, by the sample resource pass (SPEC-005). |

## Install

1. Copy the `.claude/` folder from this folder into the root of the project.
2. Make sure the `backend-scaffold/` documents are available in the project, so that `backend-scaffold/AGENTS.md` exists.
3. Start Claude Code in the project and run the `setup-backend` command.

```text
/setup-backend
```

## Without the adapter

The neutral documents work without this adapter. Any coding agent can read `backend-scaffold/AGENTS.md` and follow its workflow. Nothing in the entry guide depends on this folder.

## Permissions

The adapter asks for no tool permission beyond reading the documents and writing the project. Examples use placeholders such as `<change-me>`. Never put a real secret in a file.
