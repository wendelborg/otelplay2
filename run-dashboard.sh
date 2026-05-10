#!/usr/bin/env bash
set -euo pipefail

# Standalone .NET Aspire Dashboard — receives OTLP from otelplay2.
#   UI:        http://localhost:18888
#   OTLP gRPC: localhost:4317  (mapped from container port 18889)
#
# The OTLP port matches the OpenTelemetry SDK default, so the app
# needs no OTEL_EXPORTER_OTLP_ENDPOINT env var.

docker run --rm -it \
  -p 18888:18888 \
  -p 4317:18889 \
  -e DOTNET_DASHBOARD_UNSECURED_ALLOW_ANONYMOUS=true \
  --name aspire-dashboard \
  mcr.microsoft.com/dotnet/aspire-dashboard:latest
