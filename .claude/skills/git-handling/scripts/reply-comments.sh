#!/usr/bin/env bash
# Reply to addressed review threads of the current branch's open pull request.
#
# Usage:
#   reply-comments.sh --replies-file <path>
#
#   --replies-file  JSON array: [{"commentId": <id>, "reply": "Done" | "<justification>"}]
#                   commentId is the top-level review comment of the thread.
#
# Reply is "Done" when the comment was fixed as requested, otherwise a justification
# (at least 20 characters) of why the comment is incorrect or was not applied.
# Runs only when every local commit is pushed, so "Done" refers to code visible in the PR.
# Never resolves threads.
set -euo pipefail
source "$(dirname "$0")/lib.sh"

replies_file=''
while [[ $# -gt 0 ]]; do
  case "$1" in
    --replies-file) replies_file="${2:-}"; shift 2 ;;
    *) die "unknown argument '$1'" ;;
  esac
done

[[ -n "$replies_file" && -s "$replies_file" ]] || die "--replies-file is required and must not be empty"
jq -e 'type == "array" and length > 0
       and all(.[]; (.commentId | type == "number") and (.reply | type == "string"))' \
  "$replies_file" >/dev/null || die "--replies-file must be a non-empty JSON array of {commentId:number, reply:string}"

repo_root
require_feature_branch
branch="$BRANCH"

pr="$(gh pr list --head "$branch" --state open --json number --jq '.[0].number // empty')"
[[ -n "$pr" ]] || die "no open PR for '$branch'"

git fetch --quiet origin "$branch" || die "cannot fetch origin/$branch"
[[ -z "$(git log --oneline "origin/$branch..HEAD")" ]] || die "unpushed commits; push them first (push.sh)"
[[ -z "$(git status --porcelain)" ]] || die "uncommitted changes; commit and push them first"

repo="$(gh repo view --json nameWithOwner --jq '.nameWithOwner')"
top_level_ids="$(gh api --paginate "repos/$repo/pulls/$pr/comments" --jq '.[] | select(.in_reply_to_id == null) | .id')"

# Validate everything before posting anything.
while IFS=$'\t' read -r id reply; do
  grep -qx "$id" <<< "$top_level_ids" || die "comment $id is not a top-level review comment of PR #$pr"
  if [[ "$reply" != "Done" ]]; then
    (( ${#reply} >= 20 )) || die "reply to $id must be 'Done' or a justification of at least 20 characters"
  fi
done < <(jq -r '.[] | [(.commentId | tostring), (.reply | gsub("[\t\n]"; " "))] | @tsv' "$replies_file")

echo "== replies on PR #$pr"
count="$(jq 'length' "$replies_file")"
for (( i = 0; i < count; i++ )); do
  id="$(jq -r ".[$i].commentId" "$replies_file")"
  jq -r ".[$i].reply" "$replies_file" \
    | gh api --method POST "repos/$repo/pulls/$pr/comments/$id/replies" -F body=@- --jq '"  \(.in_reply_to_id): \(.html_url)"'
done

echo "== done"
