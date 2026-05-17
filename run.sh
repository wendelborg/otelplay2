#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"
exec aspire run --apphost AppHost/AppHost.csproj "$@"
