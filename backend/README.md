# otelplay2

ASP.NET Core 10 minimal API using Serilog for logging, with optional
OpenTelemetry export (traces, metrics, logs) over OTLP, plus a Scalar
API reference UI.

## Prerequisites

- .NET 10 SDK
- Docker (for the local telemetry backend)

## Run

Two terminals.

**1. Start the telemetry backend** — standalone .NET Aspire Dashboard:

```bash
./run-dashboard.sh
```

- UI:        <http://localhost:18888>
- OTLP gRPC: `localhost:4317`

The OTLP port matches the OpenTelemetry SDK default, so the app needs no
`OTEL_EXPORTER_OTLP_ENDPOINT` env var.

**2. Run the app with OTel enabled:**

```bash
dotnet run -- --otel        # or  dotnet run -- -o
```

Without the flag the app runs normally with no telemetry export. Note the
bare `--`: it stops `dotnet run` from consuming the flag, so it reaches
the app.

Then:

- Hit the API: <https://localhost:7xxx/weatherforecast> (port shown on startup)
- API explorer: <https://localhost:7xxx/> (redirects to Scalar at `/scalar/v1`)
- OpenAPI doc: <https://localhost:7xxx/openapi/v1.json>

Telemetry from each request appears in the dashboard at
<http://localhost:18888> under Traces, Metrics, and Structured logs.

## What's wired up

**Serilog** is the logger and is always active. It writes to:

- **Console** — always
- **OpenTelemetry (OTLP)** — only when started with `--otel` / `-o`

**OpenTelemetry SDK** for traces and metrics is only registered when
started with `--otel` / `-o`. Without the flag the SDK is not added —
no exporter overhead, no connection attempts.

When active, signals are wired in `Program.cs` as:

- **Traces:** ASP.NET Core incoming requests, outgoing HttpClient calls (OTel SDK)
- **Metrics:** ASP.NET Core, HttpClient, .NET runtime (GC, threadpool, etc.) (OTel SDK)
- **Logs:** all `ILogger<T>` output via Serilog → OTLP sink

Resource attribute `service.name` is set to `otelplay2` for both pipelines.

## Pointing at a different backend

Override the endpoint via env var — no code change needed:

```bash
OTEL_EXPORTER_OTLP_ENDPOINT=http://your-collector:4317 dotnet run -- --otel
```
