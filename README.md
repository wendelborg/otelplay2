# otelplay2

A small full-stack project for experimenting with OpenTelemetry,
Serilog, and a typed/validated frontend pipeline.

## Layout

```
otelplay2/
├── backend/    ASP.NET Core 10 minimal API + Serilog (+ optional OTel)
└── frontend/   React 19 + Vite + TanStack Query + Zod (typed via OpenAPI)
```

Each project has its own README with details on running and configuring it:

- [`backend/README.md`](./backend/README.md) — running the API, OTel
  flag, Aspire Dashboard
- [`frontend/README.md`](./frontend/README.md) — Vite defaults

## Backend → frontend in one picture

```
┌──────────────┐  /openapi/v1.json   ┌─────────────────┐
│   backend    │ ─────────────────▶ │ prepare-spec.cjs │
│  ASP.NET 10  │   (OpenAPI 3.1)    │ (normalize 3.1)  │
└──────────────┘                    └────────┬─────────┘
                                             │ openapi.json (gitignored)
                                             ▼
                                       ┌──────────┐
                                       │  orval   │
                                       └────┬─────┘
                                            │ generates
                       ┌────────────────────┼────────────────────┐
                       ▼                    ▼                    ▼
              src/api/generated/    src/api/generated/   src/api/generated/
                 endpoints.ts            models/             zod/index.ts
              (TanStack Query        (TS request/         (Zod schemas for
                  hooks)             response types)      runtime checks)
```

## Running locally

Three things may want to be running at once. Each in its own terminal:

**1. (Optional) Telemetry backend** — only needed when you want to see
traces/metrics/logs:

```bash
cd backend
./run-dashboard.sh                      # Aspire Dashboard at http://localhost:18888
```

**2. Backend API:**

```bash
cd backend
dotnet run                              # plain
dotnet run -- --otel                    # with OpenTelemetry export
```

The API listens on `http://localhost:5095`. In Development the OpenAPI
document is at `/openapi/v1.json` and the Scalar API explorer is at
`/scalar/v1`.

**3. Frontend:**

```bash
cd frontend
npm install                             # first time only
npm run gen:api                         # regenerate types + zod + hooks
npm run dev                             # Vite dev server
```

`npm run gen:api` requires the backend to be running so it can fetch the
live OpenAPI doc. Re-run it any time the API surface changes.

## Schema generation, in detail

The frontend never hand-writes API types or response schemas — they
come from the backend's OpenAPI doc, every time.

The pipeline runs in two steps inside `npm run gen:api`:

### Step 1 — `node prepare-spec.cjs`

Fetches `http://localhost:5095/openapi/v1.json`, applies a few small
rewrites, and writes `frontend/openapi.json`. The rewrites work around
gaps in orval's and Zod 4's OpenAPI 3.1 support; each is documented at
the top of `frontend/prepare-spec.cjs`:

| OpenAPI 3.1 form | Rewritten to |
| --- | --- |
| `type: ["null", T]` (nullable T) | `type: T, nullable: true` |
| `type: ["integer", "string"]` (.NET int64) | `type: "integer"` |
| `pattern` on numeric type | dropped (Zod 4 has no `.regex()` on `ZodNumber`) |

The backend keeps emitting modern OpenAPI 3.1 — this shim is purely a
client-side concession we expect to delete piece by piece as the
ecosystem catches up.

### Step 2 — `orval`

Reads `openapi.json` (per `orval.config.ts`) and emits two output sets:

- **`api`** target — TanStack Query hooks + fetch implementations + TS
  models (`src/api/generated/endpoints.ts`, `src/api/generated/models/`)
- **`apiZod`** target — Zod schemas for every operation
  (`src/api/generated/zod/index.ts`)

## Frontend stack

| Layer | What it does | Where it lives |
| --- | --- | --- |
| **Vite + React 19 + TS** | dev server, bundler, UI | `vite.config.ts`, `src/main.tsx`, `src/App.tsx` |
| **TanStack Query** | client-side data fetching/caching | `QueryClientProvider` in `src/main.tsx` |
| **Zod v4** | runtime response validation | schemas under `src/api/generated/zod/` |
| **Orval** (dev only) | OpenAPI → hooks + types + zod | `orval.config.ts`, `prepare-spec.cjs` |

Nothing under `src/api/generated/` is hand-written — re-run
`npm run gen:api` instead of editing it.

## Using the generated code

Hooks come typed; pair each one with the matching Zod schema in
`select` to get runtime validation. The pattern:

```tsx
import { useGetWeatherForecast } from './api/generated/endpoints'
import { getWeatherForecastResponse } from './api/generated/zod'

export function Forecast() {
  const { data, isLoading, error } = useGetWeatherForecast({
    query: {
      select: (response) => getWeatherForecastResponse.parse(response.data),
    },
  })

  if (isLoading) return <p>Loading…</p>
  if (error) return <p>Error: {String(error)}</p>
  return <pre>{JSON.stringify(data, null, 2)}</pre>
}
```

What this gives you:

- **Compile-time safety** — `data` is typed as `WeatherForecast[]`,
  derived from the C# record on the backend.
- **Runtime safety** — `getWeatherForecastResponse.parse(...)` throws if
  the API ever returns something other than what the spec promises
  (silent contract drift becomes a loud error).
- **Caching, refetch, suspense** — courtesy of TanStack Query, no extra
  wiring per call.

A working component lives at `frontend/src/components/Forecast.tsx`.

## Adding a new endpoint

1. Add the route on the backend (`backend/Program.cs`) — give it a
   `.WithName(...)` so the generated hook gets a sensible name.
2. With the backend running, in `frontend/`: `npm run gen:api`.
3. Import the new `useXxx` hook from `./api/generated/endpoints` and
   the matching Zod schema from `./api/generated/zod`. Use the same
   `select: schema.parse` pattern.

Renamed an endpoint or changed a field type? Re-run `npm run gen:api`
and let TypeScript point at every place that needs updating.

## Known follow-ups

- **CORS** — the frontend (`:5173`) calling the backend (`:5095`)
  doesn't yet work in the browser; the backend has no CORS policy. One
  small `Program.cs` change away.
- **Frontend telemetry** — the OTel pipeline currently only covers the
  backend. Browser-side OTel (traces from button clicks, page loads,
  `fetch` spans) and trace context propagation between the two are not
  set up.
