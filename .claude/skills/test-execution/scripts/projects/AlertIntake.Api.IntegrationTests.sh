#!/usr/bin/env bash
# test-project: tests/AlertIntake.Api.IntegrationTests/AlertIntake.Api.IntegrationTests.csproj
# Usage: AlertIntake.Api.IntegrationTests.sh [dotnet test options, e.g. --no-build]
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
exec dotnet test "tests/AlertIntake.Api.IntegrationTests/AlertIntake.Api.IntegrationTests.csproj" "$@"
