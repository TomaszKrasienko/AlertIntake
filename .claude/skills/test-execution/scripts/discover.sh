#!/usr/bin/env bash
# List test projects and keep one run script per project in ./projects.
#
# Usage: discover.sh
#
# Output, one line per script:
#   OK      <script>  <project>   script exists
#   CREATED <script>  <project>   script was missing and has been written
#   STALE   <script>  <project>   the project in the script header no longer exists
#
# Only .NET test projects are created automatically. Scripts for other kinds of tests are
# written by hand and need the same "# test-project: <path>" header.
set -euo pipefail

scripts_dir=$(cd "$(dirname "$0")" && pwd)
cd "$(git -C "$scripts_dir" rev-parse --show-toplevel)"
projects_dir="$scripts_dir/projects"
mkdir -p "$projects_dir"

header() { sed -n 's/^# test-project: //p' "$1" | head -1; }

while IFS= read -r project; do
  [[ -f "$project" ]] || continue
  dotnet restore "$project" >/dev/null
  [[ "$(dotnet msbuild "$project" -getProperty:IsTestProject)" == "true" ]] || continue

  script=''
  for candidate in "$projects_dir"/*.sh; do
    if [[ -f "$candidate" && "$(header "$candidate")" == "$project" ]]; then
      script="$candidate"
    fi
  done

  status=OK
  if [[ -z "$script" ]]; then
    status=CREATED
    script="$projects_dir/$(basename "$project" .csproj).sh"
    cat > "$script" <<SCRIPT
#!/usr/bin/env bash
# test-project: $project
# Usage: $(basename "$script") [dotnet test options, e.g. --no-build]
set -euo pipefail
cd "\$(git -C "\$(dirname "\$0")" rev-parse --show-toplevel)"
exec dotnet test "$project" "\$@"
SCRIPT
    chmod +x "$script"
  fi
  echo "$status ${script#"$PWD"/} $project"
done < <(git ls-files --cached --others --exclude-standard '*.csproj')

for script in "$projects_dir"/*.sh; do
  [[ -f "$script" ]] || continue
  project=$(header "$script")
  if [[ -z "$project" || ! -e "$project" ]]; then
    echo "STALE ${script#"$PWD"/} ${project:-<no header>}"
  fi
done
