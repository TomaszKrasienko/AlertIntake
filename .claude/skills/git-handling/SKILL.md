---
name: git-handling
description: Git operations for this repository, executed by the gitter subagent (run only by gitter, never directly). Covers creating a new branch with its first commit via scripts, using Conventional Commits and type-prefixed branch names. If the user asks to commit or create a branch, launch the gitter subagent instead.
user-invocable: false
---

# git-handling

Git operations go through the scripts in `scripts/` (relative to this skill: `.claude/skills/git-handling/scripts/`). Do not run the equivalent raw git commands yourself; the scripts enforce the naming rules and verification.

## Naming

Types (same set for branches and commits): `feature`, `fix`, `chore`, `docs`, `refactor`, `test`.

- **Branch:** `<type>/<kebab-name>`, e.g. `feature/alert-endpoint`, `fix/lease-expiry`.
- **Commit header:** `<type>(<scope>): <subject>`, scope optional, e.g. `feature(api): add alertmanager webhook endpoint`.
  - Subject: imperative, lower-case start, no trailing period, header ≤ 72 chars.
  - Scope: kebab-case area of the change (`api`, `ui`, `workflow`, `application`, `tests`, `claude`).
- **Body:** optional; the why, then a short bullet list of main changes. English.
- **Trailers:** appended verbatim at the end (e.g. `Co-Authored-By:` lines given in the prompt).

Pick the type from the dominant change: new behavior → `feature`, bug fix → `fix`, tooling/config/scaffolding → `chore`, docs only → `docs`, tests only → `test`, behavior-preserving restructure → `refactor`.

## Operations

### New branch + first commit

Use when the work is on `main`/`master` or needs its own branch.

```bash
.claude/skills/git-handling/scripts/new-branch-commit.sh \
  --type feature --name alert-endpoint \
  --scope api --subject "add alertmanager webhook endpoint" \
  --body $'Why the change is needed.\n\n- main change one\n- main change two' \
  --trailer "Co-Authored-By: ..." --trailer "Claude-Session: ..."
```

The script validates the arguments, refuses if the branch exists or there is nothing to commit, runs `dotnet build` and `dotnet test` (stops on failure, before creating the branch), then creates `<type>/<name>`, stages all changes and commits.

Other operations (commit on an existing branch, etc.) get their own script here when needed.

## Rules

- Never push, merge, rebase, reset, or touch remotes. Never commit on `main`, `master` or `release/*`.
- Never edit project files to make a script pass. If a script fails (validation, build, tests) or the changes contain suspicious files (`.env`, keys, `settings.local.json`), stop and report.
