#!/usr/bin/env bash
# test-project: tests/AlertIntake.Infrastructure.UnitTests/AlertIntake.Infrastructure.UnitTests.csproj
# Usage: AlertIntake.Infrastructure.UnitTests.sh [dotnet test options, e.g. --no-build]
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
exec dotnet test "tests/AlertIntake.Infrastructure.UnitTests/AlertIntake.Infrastructure.UnitTests.csproj" "$@"
