#!/usr/bin/env bash
set -euo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"
exec python3 "$repo/linux/package.py" "${LANMESSENGER_BUILD_ROOT:-$repo/../outputs/.build/linux-release}"
