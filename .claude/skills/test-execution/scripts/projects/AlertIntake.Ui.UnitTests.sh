#!/usr/bin/env bash
# test-project: tests/AlertIntake.Ui.UnitTests/AlertIntake.Ui.UnitTests.csproj
# Usage: AlertIntake.Ui.UnitTests.sh [dotnet test options, e.g. --no-build]
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
exec dotnet test "tests/AlertIntake.Ui.UnitTests/AlertIntake.Ui.UnitTests.csproj" "$@"
