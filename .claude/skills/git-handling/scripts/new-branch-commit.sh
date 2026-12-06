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

types='feature|fix|chore|docs|refactor|test'
type='' name='' subject='' scope='' body=''
trailers=()

die() { echo "error: $*" >&2; exit 1; }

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

[[ "$type" =~ ^($types)$ ]]          || die "--type must be one of: ${types//|/, }"
[[ "$name" =~ ^[a-z0-9]+(-[a-z0-9]+)*$ ]] || die "--name must be kebab-case"
[[ -z "$scope" || "$scope" =~ ^[a-z0-9]+(-[a-z0-9]+)*$ ]] || die "--scope must be kebab-case"
[[ -n "$subject" ]]                  || die "--subject is required"
[[ "$subject" != *. ]]               || die "--subject must not end with a period"

header="$type${scope:+($scope)}: $subject"
(( ${#header} <= 72 )) || die "commit header longer than 72 chars: '$header'"

cd "$(git rev-parse --show-toplevel)"
branch="$type/$name"

git show-ref --verify --quiet "refs/heads/$branch" && die "branch '$branch' already exists"
[[ -n "$(git status --porcelain)" ]] || die "nothing to commit"

echo "== verify: dotnet build"
dotnet build AlertIntake.slnx -nologo -v q
echo "== verify: dotnet test"
dotnet test AlertIntake.slnx --no-build -nologo -v q

git switch -c "$branch"

msg_file="$(mktemp)"
trap 'rm -f "$msg_file"' EXIT
{
  printf '%s\n' "$header"
  [[ -n "$body" ]] && printf '\n%s\n' "$body"
  if (( ${#trailers[@]} )); then
    printf '\n'
    printf '%s\n' "${trailers[@]}"
  fi
} > "$msg_file"

git add -A
git commit -F "$msg_file"
echo "== done"
git log --oneline -1
