#!/usr/bin/env bash
# Push new commits of the current branch to its existing open pull request.
#
# Usage:
#   push.sh
#
# Use when an open PR for the branch already exists (otherwise use push-pr.sh).
# Never force-pushes; refuses protected branches, uncommitted changes, a missing open PR,
# or nothing new to push.
#
# After the push it records the pushed commits in the PR description under '## After review':
# one bullet per commit (header + short hash) with the commit body's bullets nested below,
# plus a bullet listing test methods added by these commits (see after-review.awk). The section is created
# before the footer ('🤖 Generated with ...') if missing; later rounds append to it.
set -euo pipefail
source "$(dirname "$0")/lib.sh"

[[ $# -eq 0 ]] || die "push.sh takes no arguments"

repo_root
require_feature_branch
branch="$BRANCH"

[[ -z "$(git status --porcelain)" ]] || die "uncommitted changes; commit them first"

pr="$(gh pr list --head "$branch" --state open --json number --jq '.[0].number // empty')"
[[ -n "$pr" ]] || die "no open PR for '$branch'; use push-pr.sh to push and open one"

git fetch --quiet origin "$branch" || die "cannot fetch origin/$branch"
git merge-base --is-ancestor "origin/$branch" HEAD \
  || die "origin/$branch has commits not in HEAD; resolve manually (no force-push)"
[[ -n "$(git log --oneline "origin/$branch..HEAD")" ]] || die "nothing to push"

range="origin/$branch..HEAD"
bullets="$(mktemp)"
body="$(mktemp)"
trap 'rm -f "$bullets" "$body" "$body.new"' EXIT

# One bullet per commit, oldest first, with the body's own bullets nested below.
while IFS= read -r sha; do
  printf -- '- %s (%s)\n' "$(git log -1 --format=%s "$sha")" "$(git rev-parse --short "$sha")"
  git log -1 --format=%b "$sha" | sed -n 's/^- \(.*\)$/  - \1/p'
done < <(git rev-list --reverse "$range") > "$bullets"

tests="$(git diff "$range" -- tests/ \
  | sed -nE 's/^\+[[:space:]]*public[[:space:]]+(async[[:space:]]+Task|void)[[:space:]]+(Given[A-Za-z0-9_]+)\(.*/\2/p' \
  | sort -u)"
if [[ -n "$tests" ]]; then
  echo "- Tests added:" >> "$bullets"
  sed 's/^/  - /' <<< "$tests" >> "$bullets"
fi

verify

echo "== push"
git push origin "$branch"

echo "== pull request description: ## After review"
gh pr view "$pr" --json body --jq '.body' > "$body"
has_section="$(grep -qx '## After review' "$body" && echo 1 || echo 0)"
awk -v bullets="$bullets" -v has_section="$has_section" -f "$(dirname "$0")/after-review.awk" "$body" > "$body.new"
gh pr edit "$pr" --body-file "$body.new" >/dev/null

echo "== done: PR #$pr updated"
gh pr view "$pr" --json url --jq '.url'
