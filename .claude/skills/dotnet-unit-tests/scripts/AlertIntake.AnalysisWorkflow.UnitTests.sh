#!/usr/bin/env bash
# test-project: tests/AlertIntake.AnalysisWorkflow.UnitTests/AlertIntake.AnalysisWorkflow.UnitTests.csproj
# Usage: AlertIntake.AnalysisWorkflow.UnitTests.sh [dotnet test options, e.g. --no-build]
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
exec dotnet test "tests/AlertIntake.AnalysisWorkflow.UnitTests/AlertIntake.AnalysisWorkflow.UnitTests.csproj" "$@"
