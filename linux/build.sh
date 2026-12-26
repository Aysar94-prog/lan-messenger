#!/usr/bin/env bash
set -euo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${LANMESSENGER_BUILD_ROOT:-$repo/../outputs/.build/linux-release}"
mkdir -p "$out"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
dotnet publish "$repo/linux/LanMessenger.Linux.csproj" -c Release -r linux-x64 \
  --self-contained true --configfile "$repo/linux/NuGet.Config" \
  -p:RuntimeFrameworkVersion=9.0.22 -p:PublishSingleFile=false -p:PublishTrimmed=false -o "$out/app"
printf 'Build ready: %s\n' "$out/app"
