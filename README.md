# Stagehand

Feature flags for every stage.

Stagehand manages on/off feature flags per environment. It runs as a single ASP.NET Core deployment with SQL Server and includes a small Razor Pages dashboard and an HTTP API. The .NET client supplies remote flags to Microsoft Feature Management, so applications can keep calling `IFeatureManager`.

## Get started

1. Copy `.env.example` to `.env` and set strong, distinct passwords.
2. Run `docker compose up --build -d`.
3. Open http://localhost:8080 and sign in with the bootstrap admin. Create a flag, toggle it for an environment, and issue a service key from the dashboard.

See [setup and API examples](docs/setup.md) for running against an existing SQL Server and integrating a microservice. See [architecture and custom access](docs/architecture.md) for module boundaries and instructions to integrate your own authorization.

## Behavior

- An initial database has `development`, `staging`, and `production`. Admins can add environments. Flags default to off in every environment.
- Flag keys are case-sensitive and stay stable. Admins can edit descriptions and toggle values.
- Services fetch an environment snapshot using a revocable environment-scoped credential. The .NET client refreshes every 30 seconds by default, uses conditional requests, and retains the last valid snapshot in memory. Enable SSE to refresh sooner when a flag changes.
- A remote definition takes precedence, including an explicit off value. Existing configuration supplies flags that are absent from the snapshot and provides startup values while the first refresh is pending.

## Tests

Run `dotnet test Stagehand.slnx` with the .NET 10 SDK. The suite uses an in-process HTTP server and a simulated remote flag source to exercise request authorization, conditional reads, flag validation, and client fallback without Docker or SQL Server.
