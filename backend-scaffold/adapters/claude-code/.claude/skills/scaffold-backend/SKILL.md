---
name: scaffold-backend
description: Scaffold a backend by running the build passes of the neutral standard in numeric order. Use after the choices are collected.
---

# Scaffold Backend

This skill points to the "Scaffold" part of the workflow in `backend-scaffold/AGENTS.md`. It holds no rules of its own.

1. Read `backend-scaffold/AGENTS.md`. Confirm every choice has an effective answer.
2. Run the specs in `standard/specs/` in numeric order.
3. For each spec, read the spec with the same number in the chosen stack folder.
4. Create only what does not exist.
5. If a prerequisite pass is missing, stop and name the missing pass.
6. When all passes are done, use the `verify-backend` skill.
