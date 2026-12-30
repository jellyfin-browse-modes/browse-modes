#!/usr/bin/env bash
# Every check a merge needs. Changes no source files. Used by the guardrails and by CI.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

# /opt/dotnet is appended for machines where dotnet is not on PATH.
export PATH="$PATH:/opt/dotnet" DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
plugin=plugin/Jellyfin.Plugin.BrowseModes
tests=tests/Jellyfin.Plugin.BrowseModes.Tests

echo "== ShellCheck"
shellcheck -S warning install-browse-modes.sh scripts/*.sh tests/*.sh

echo "== C# formatting"
dotnet format "$plugin" --verify-no-changes
dotnet format "$tests" --verify-no-changes

echo "== Build (warnings are errors)"
dotnet build "$plugin" -c Release --no-incremental -warnaserror

echo "== C# tests"
dotnet test "$tests"

for t in tests/test-installer.sh tests/test-docker.sh tests/test-interactive.sh; do
  echo "== $t"
  bash "$t"
done
