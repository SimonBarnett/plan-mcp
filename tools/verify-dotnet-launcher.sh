#!/usr/bin/env bash
# FR #323: Linux build-seat gate — restore + unit tests (no win-x64 publish).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "${ROOT}"

if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet: command not found (run tools/install-dotnet-sdk.sh or use .cursor/environment.json baseInstall)" >&2
  exit 127
fi

dotnet --version
dotnet restore launcher/PlanAgent.csproj
dotnet restore launcher.Tests/PlanAgent.Tests.csproj
dotnet build launcher.Tests/PlanAgent.Tests.csproj -c Release --no-restore
# VersionScriptTests needs pwsh (Windows CI); Linux seats still compile managed tests.
dotnet test launcher.Tests/PlanAgent.Tests.csproj -c Release --no-build \
  --filter "FullyQualifiedName!~VersionScriptTests"
echo "verify-dotnet-launcher: ok"