#!/usr/bin/env bash
# Push new commits of the current branch to its existing open pull request.
#
# Usage:
#   push.sh
#
# Use when an open PR for the branch already exists (otherwise use push-pr.sh).
# Never force-pushes; refuses protected branches, uncommitted changes, a missing open PR,
# or nothing new to push.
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

verify

echo "== push"
git push origin "$branch"

echo "== done: PR #$pr updated"
gh pr view "$pr" --json url --jq '.url'
