#!/usr/bin/env bash
# test-project: tests/AlertIntake.Application.UnitTests/AlertIntake.Application.UnitTests.csproj
# Usage: AlertIntake.Application.UnitTests.sh [dotnet test options, e.g. --no-build]
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
exec dotnet test "tests/AlertIntake.Application.UnitTests/AlertIntake.Application.UnitTests.csproj" "$@"
