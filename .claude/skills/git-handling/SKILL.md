---
name: git-handling
description: Git operations for this repository, executed by the gitter subagent (run only by gitter, never directly). Covers creating a new branch with its first commit, committing on an existing branch, pushing a branch with a draft pull request, pushing new commits to an existing pull request, and replying to addressed review threads via scripts, using Conventional Commits and type-prefixed branch names. If the user asks to commit or create a branch, launch the gitter subagent instead.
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

### Commit on the current branch

Use when already on a `<type>/<name>` feature branch.

```bash
.claude/skills/git-handling/scripts/commit.sh \
  --type fix --scope application --subject "handle expired lease on claim" \
  [--body "..."] [--trailer "..."]...
```

Same arguments as above without `--name`; the type may differ from the branch type. The script refuses on protected branches, branches not named `<type>/<name>`, or nothing to commit; runs `dotnet build` and `dotnet test`; stages all changes and commits.

### Push + draft pull request

Use when the branch's commits are ready for review.

1. Read `.github/pull_request_template.md` and `git log --format='%h %B' <base>..HEAD` plus `git diff --stat <base>...HEAD`.
2. Write the PR description to a temp file (`mktemp`): keep every `##` and `###` heading of the template in order, replace each `<!-- ... -->` comment with content that follows that comment's instruction (English, concise; `N/A` if a section has nothing), for `Tested by`, list the actual test method names (from `git diff <base>...HEAD` on `tests/`), one bullet per test, grouped under Unit/Integration; then append the footer lines given in the prompt.
3. Run:

```bash
.claude/skills/git-handling/scripts/push-pr.sh \
  --title "feature(api): add alertmanager webhook endpoint" \
  --body-file "$body" [--base main]
```

- `--title`: same form as a commit header; for a single-commit branch, reuse its header.
- `--base`: target branch, default `main`.

The script refuses on protected branches, branches not named `<type>/<name>`, uncommitted changes, a body missing template headings (`##`/`###`) or still containing template comments, an existing open PR for the branch, or no commits ahead of base. It runs `dotnet build` and `dotnet test`, pushes with `-u origin <branch>`, and opens a **draft** PR. Report the PR URL.

### Push to an existing pull request

Use when the branch already has an open PR and new commits must reach it (e.g. fixes after review).

```bash
.claude/skills/git-handling/scripts/push.sh
```

The script refuses on protected branches, branches not named `<type>/<name>`, uncommitted changes, no open PR for the branch (use `push-pr.sh` then), a remote branch that has diverged from `HEAD`, or nothing to push. It runs `dotnet build` and `dotnet test` and pushes with `git push origin <branch>` (never force). After pushing, it updates the PR description (title unchanged): under a `## After review` section it adds one bullet per pushed commit (`<header> (<short hash>)`) with the commit body's bullets nested below, plus a `Tests added:` bullet with the new test method names. The section is created before the footer (`🤖 Generated with ...`) if missing; later review rounds append to it (`scripts/after-review.awk`). Write commit bodies as bullet lists so the section reads well. Report the PR URL.

### Reply to addressed review threads

Use after review fixes are pushed (`push.sh`), for every review thread that was handled.

1. Write a JSON file (`mktemp`) with one entry per handled thread, using the thread's top-level review comment id:

   ```json
   [
     {"commentId": 4816228614, "reply": "Done"},
     {"commentId": 4816233370, "reply": "Not applied: <why the comment is incorrect or does not apply here>"}
   ]
   ```

   - `"Done"` (exactly) when the comment was fixed as requested.
   - Otherwise a short justification (English, at least 20 characters) of why the comment is incorrect or was not applied. The ids and the Done/justification decision come from the prompt; do not decide them yourself.
2. Run:

```bash
.claude/skills/git-handling/scripts/reply-comments.sh --replies-file "$replies"
```

The script refuses when the branch has no open PR, has unpushed or uncommitted changes, an id is not a top-level review comment of that PR, or a non-"Done" reply is shorter than 20 characters; it validates every entry before posting any. It posts each reply into its thread and never resolves threads. Report the reply URLs.

Other operations get their own script here when needed; shared helpers (naming validation, verification, commit) live in `scripts/lib.sh`.

## Rules

- Push only through `push-pr.sh` (new PR) or `push.sh` (existing PR). Comment on a PR only through `reply-comments.sh`. Never merge, rebase, reset, force-push, or change remotes. Never commit on or push to `main`, `master` or `release/*`.
- Never edit project files to make a script pass. If a script fails (validation, build, tests) or the changes contain suspicious files (`.env`, keys, `settings.local.json`), stop and report.
