#!/usr/bin/env bash
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
failed=0
run_stage() { local name="$1"; shift; echo "== $name =="; if "$@"; then echo "PASS: $name"; else echo "FAIL: $name"; failed=1; fi; }
if command -v python >/dev/null 2>&1; then (cd "$ROOT/ai-service" && python -m pytest tests -q) || failed=1; else echo 'NOT RUN: Python missing'; failed=1; fi
if command -v dotnet >/dev/null 2>&1; then (cd "$ROOT/backend/SmartTech.Api" && dotnet build --nologo) || failed=1; else echo 'NOT RUN: .NET SDK missing'; failed=1; fi
if command -v npm >/dev/null 2>&1 && test -d "$ROOT/frontend/node_modules"; then (cd "$ROOT/frontend" && npm run build) || failed=1; else echo 'NOT RUN: npm or frontend dependencies missing'; failed=1; fi
exit "$failed"
