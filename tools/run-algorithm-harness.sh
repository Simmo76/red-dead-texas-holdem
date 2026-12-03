#!/usr/bin/env bash
# Fast engine-only gate for poker logistics / algorithm changes.
# Skips the 10k-hand soak unless RUN_SIMULATION_10K=1.
# From repo root: tools/run-algorithm-harness.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

PROJ="DotNet/CinematicPoker.Engine.Tests/CinematicPoker.Engine.Tests.csproj"

if [[ "${RUN_SIMULATION_10K:-}" == "1" ]]; then
  echo "== Engine (dotnet test, full suite incl. Simulation category) =="
  dotnet test "$PROJ" --nologo
else
  echo "== Engine (dotnet test, excluding Category=Simulation) =="
  dotnet test "$PROJ" --nologo --filter "Category!=Simulation"
fi

echo "Algorithm harness: passed"