#!/usr/bin/env bash
# Create a new branch from the current HEAD, verify, and make its first commit.
#
# Usage:
#   new-branch-commit.sh --type <type> --name <kebab-name> --subject <text> \
#     [--scope <scope>] [--body <text>] [--trailer <line>]...
#
#   --type     feature | fix | chore | docs | refactor | test
#   --name     branch name part, kebab-case (branch = <type>/<name>)
#   --subject  commit subject, imperative, lower-case start, no trailing period
#   --scope    optional commit scope, kebab-case (header = <type>(<scope>): <subject>)
#   --body     optional commit body (may contain newlines)
#   --trailer  optional, repeatable; appended verbatim at the end of the message
set -euo pipefail
source "$(dirname "$0")/lib.sh"

type='' name='' subject='' scope='' body=''
trailers=()
while [[ $# -gt 0 ]]; do
  case "$1" in
    --type)    type="${2:-}"; shift 2 ;;
    --name)    name="${2:-}"; shift 2 ;;
    --subject) subject="${2:-}"; shift 2 ;;
    --scope)   scope="${2:-}"; shift 2 ;;
    --body)    body="${2:-}"; shift 2 ;;
    --trailer) trailers+=("${2:-}"); shift 2 ;;
    *) die "unknown argument '$1'" ;;
  esac
done

validate_commit_args "$type" "$scope" "$subject"
[[ "$name" =~ $KEBAB ]] || die "--name must be kebab-case"

repo_root
branch="$type/$name"
git show-ref --verify --quiet "refs/heads/$branch" && die "branch '$branch' already exists"
[[ -n "$(git status --porcelain)" ]] || die "nothing to commit"

verify
git switch -c "$branch"
commit_all "$HEADER" "$body" ${trailers[@]+"${trailers[@]}"}
