#!/usr/bin/env bash
# Run unit tests with Coverlet; fail if line coverage on PlinthRhino.Logic < 90%.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
export PATH="${HOME}/.dotnet:${PATH}"

# Include and Threshold (90% line) are set in PlinthRhino.Tests.csproj.
dotnet test "$ROOT/tests/PlinthRhino.Tests/PlinthRhino.Tests.csproj" -c Release \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=cobertura \
  /p:CoverletOutput="$ROOT/tests/PlinthRhino.Tests/coverage/"

echo "Coverage gate passed (≥90% line on PlinthRhino.Logic)."
