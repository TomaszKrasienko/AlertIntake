#!/usr/bin/env bash
# Verify and commit all changes on the current (existing) feature branch.
#
# Usage:
#   commit.sh --type <type> --subject <text> \
#     [--scope <scope>] [--body <text>] [--trailer <line>]...
#
#   --type     feature | fix | chore | docs | refactor | test (any type; need not match the branch)
#   --subject  commit subject, imperative, lower-case start, no trailing period
#   --scope    optional commit scope, kebab-case (header = <type>(<scope>): <subject>)
#   --body     optional commit body (may contain newlines)
#   --trailer  optional, repeatable; appended verbatim at the end of the message
set -euo pipefail
source "$(dirname "$0")/lib.sh"

type='' subject='' scope='' body=''
trailers=()
while [[ $# -gt 0 ]]; do
  case "$1" in
    --type)    type="${2:-}"; shift 2 ;;
    --subject) subject="${2:-}"; shift 2 ;;
    --scope)   scope="${2:-}"; shift 2 ;;
    --body)    body="${2:-}"; shift 2 ;;
    --trailer) trailers+=("${2:-}"); shift 2 ;;
    *) die "unknown argument '$1'" ;;
  esac
done

validate_commit_args "$type" "$scope" "$subject"

repo_root
require_feature_branch
[[ -n "$(git status --porcelain)" ]] || die "nothing to commit"

verify
commit_all "$HEADER" "$body" ${trailers[@]+"${trailers[@]}"}
