#!/usr/bin/env bash
# Push the current branch and open a draft pull request.
#
# Usage:
#   push-pr.sh --title <conventional header> --body-file <path> [--base <branch>]
#
#   --title      PR title in commit-header form: <type>(<scope>): <subject>
#   --body-file  filled-in PR description following .github/pull_request_template.md
#   --base       target branch (default: main)
#
# The body must contain every '##' and '###' heading of the template and no leftover
# template comments ('<!-- ... -->').
set -euo pipefail
source "$(dirname "$0")/lib.sh"

title='' body_file='' base='main'

while [[ $# -gt 0 ]]; do
  case "$1" in
    --title) title="${2:-}"; shift 2 ;;
    --body-file) body_file="${2:-}"; shift 2 ;;
    --base)  base="${2:-}"; shift 2 ;;
    *) die "unknown argument '$1'" ;;
  esac
done

[[ "$title" =~ ^($TYPES)(\([a-z0-9]+(-[a-z0-9]+)*\))?:\ [^\ ].*[^.]$ ]] \
  || die "--title must be '<type>(<scope>): <subject>' with type ${TYPES//|/, }, no trailing period"
(( ${#title} <= 72 )) || die "--title longer than 72 chars"

repo_root
require_feature_branch
branch="$BRANCH"
template=".github/pull_request_template.md"

[[ -z "$(git status --porcelain)" ]] || die "uncommitted changes; commit them first"
[[ -f "$template" ]]                || die "missing $template"
[[ -n "$body_file" && -s "$body_file" ]] || die "--body-file is required and must not be empty"
while IFS= read -r heading; do
  grep -qxF "$heading" "$body_file" || die "body is missing template heading '$heading'"
done < <(grep -E '^#{2,3} ' "$template")
! grep -q '<!--' "$body_file" || die "body still contains template comments; fill them in"
git rev-parse --verify --quiet "$base" >/dev/null || die "base branch '$base' not found"
[[ -n "$(git log --oneline "$base..HEAD")" ]] || die "no commits ahead of '$base'"
if [[ -n "$(gh pr list --head "$branch" --state open --json number --jq '.[].number')" ]]; then
  die "an open PR for '$branch' already exists"
fi

verify

echo "== push"
git push -u origin "$branch"

echo "== pull request"
gh pr create --draft --base "$base" --head "$branch" --title "$title" --body-file "$body_file"
