# Git

## Conventional branches and commits

Name branches `<type>/<kebab-name>` and write commit headers as `<type>(<scope>): <subject>` (scope optional), with types `feature`, `fix`, `chore`, `docs`, `refactor`, `test`.

**Why:** One predictable naming scheme for branches and history, in Conventional Commits style.
**How to apply:** Branch and commit use the same type, e.g. branch `feature/alert-endpoint`, commit `feature(api): add alertmanager webhook endpoint`. Note the type is `feature`, not `feat`. Details in `.claude/skills/git-handling/SKILL.md`.

## Git operations go through gitter

Perform git operations (branches, commits) through the `gitter` subagent, which follows the `git-handling` skill and calls its scripts with arguments it chooses.

**Why:** The scripts enforce naming and verification (`dotnet build`, `dotnet test`) consistently.
**How to apply:** Do not run raw `git switch`/`git commit`/`git push` or `gh pr create` from the main session; launch `gitter` with the operation, intent and trailers. A new kind of git operation gets a new script in `.claude/skills/git-handling/scripts/`.

## Pull requests are drafts filled from the template

Open pull requests as drafts; gitter writes the description following `.github/pull_request_template.md` (every section filled in). The user maintains the template itself.

**Why:** Consistent PR descriptions in a structure the user controls; draft until the user marks it ready.
**How to apply:** Edit the template to change the PR structure; `push-pr.sh` rejects bodies that miss a template heading or keep template comments. New commits for a PR that already exists are pushed with `push.sh` (never force-push), which appends them as bullets to a `## After review` section of the PR description (commit headers, their body bullets, and added test names).
