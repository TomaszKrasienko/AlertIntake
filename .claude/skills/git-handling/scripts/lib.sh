#!/usr/bin/env bash
# Shared helpers for git-handling scripts. Source it; do not run it.

TYPES='feature|fix|chore|docs|refactor|test'
KEBAB='^[a-z0-9]+(-[a-z0-9]+)*$'
PROTECTED='^(main|master|release/.*)$'

die() { echo "error: $*" >&2; exit 1; }

repo_root() { cd "$(git rev-parse --show-toplevel)"; }

# validate_commit_args <type> <scope> <subject> -> sets HEADER
validate_commit_args() {
  local type="$1" scope="$2" subject="$3"
  [[ "$type" =~ ^($TYPES)$ ]]              || die "--type must be one of: ${TYPES//|/, }"
  [[ -z "$scope" || "$scope" =~ $KEBAB ]]  || die "--scope must be kebab-case"
  [[ -n "$subject" ]]                      || die "--subject is required"
  [[ "$subject" != *. ]]                   || die "--subject must not end with a period"
  HEADER="$type${scope:+($scope)}: $subject"
  (( ${#HEADER} <= 72 )) || die "commit header longer than 72 chars: '$HEADER'"
}

# require_feature_branch -> sets BRANCH; dies on protected or non-<type>/ branches
require_feature_branch() {
  BRANCH="$(git branch --show-current)"
  [[ -n "$BRANCH" && ! "$BRANCH" =~ $PROTECTED ]] || die "refusing to work on protected or detached branch '$BRANCH'"
  [[ "$BRANCH" =~ ^($TYPES)/ ]] || die "branch '$BRANCH' does not follow <type>/<name>"
}

verify() {
  echo "== verify: dotnet build"
  dotnet build AlertIntake.slnx -nologo -v q
  echo "== verify: dotnet test"
  dotnet test AlertIntake.slnx --no-build -nologo -v q
}

# commit_all <header> <body> [trailer...] -> stages everything and commits
commit_all() {
  local header="$1" body="$2"; shift 2
  local msg_file; msg_file="$(mktemp)"
  {
    printf '%s\n' "$header"
    [[ -n "$body" ]] && printf '\n%s\n' "$body"
    if (( $# )); then printf '\n'; printf '%s\n' "$@"; fi
  } > "$msg_file"
  git add -A
  git commit -F "$msg_file"
  rm -f "$msg_file"
  echo "== done"
  git log --oneline -1
}
