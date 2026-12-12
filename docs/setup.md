# Setup

## Local Docker Compose

Install Docker with Compose. Copy `.env.example` to `.env`. Use a strong SQL Server password and a different admin password with at least 12 characters, including upper and lower case, a digit, and punctuation. For the sample Compose setup, use letters, digits and `!` or `_` to avoid connection-string and interpolation characters.

Run `docker compose up --build -d` and visit http://localhost:8080. Compose starts SQL Server Developer Edition, applies the EF Core migrations, and creates the configured admin if needed. The bootstrap password is used when the account is created. After verifying sign-in, remove it from `.env` and recreate the web container to remove the secret from its runtime configuration. SQL data and dashboard signing keys persist in named volumes. Use `docker compose logs web` to diagnose startup failures and `docker compose down` to stop the stack.

## Upgrade an existing deployment

Keep the existing SQL connection string. New Compose deployments default to a database named `Stagehand`. To reuse your data, set `SQL_DATABASE` to your existing database name and use the same Compose project name so its volumes are reused.

Stop all previous-version instances before starting Stagehand. The rename changes the SQL application-lock name and ASP.NET Core Data Protection application name. Dashboard users must sign in again, and admin API consumers must request a new token. Existing service keys remain valid.

For .NET consumers, switch to the `Stagehand.Flags` package and namespace, call `AddStagehand`, and rename the configuration section and environment-variable prefix to `Stagehand`.

## Existing SQL Server

Set `ConnectionStrings__SqlServer`, `Access__BootstrapUsername`, and `Access__BootstrapPassword` for the first deployment. For development, set `Database__MigrateOnStartup=true` to apply the migrations automatically. For a deployed environment, apply the migrations in a separate step with a schema deployment account and run the app with a database user limited to the required data operations. Use a valid SQL Server TLS certificate and serve dashboard and API traffic over HTTPS. On the container, mount persistent storage at `/keys` for ASP.NET Core Data Protection keys and restrict access to that volume.

Build the container with `docker build -t stagehand-flags .`. For local development with the .NET 10 SDK, run `dotnet build Stagehand.slnx` followed by `dotnet run --project src/Web` with the environment variables above. To generate an idempotent SQL migration script, install the `dotnet-ef` tool at the EF Core package version and run:

```sh
dotnet ef migrations script --idempotent --project src/Infrastructure --startup-project src/Web --context Database -o flags.sql
```

## HTTP API

Use `POST /api/admin/login` with JSON fields `username` and `password`. Use the response's `accessToken` as a bearer token on admin endpoints.

| Method and route | JSON body |
|---|---|
| `GET /api/admin/flags` | — |
| `POST /api/admin/flags` | `{"key":"NewCheckout","description":"New checkout flow"}` |
| `PATCH /api/admin/flags/{key}` | `{"description":"Updated description"}` |
| `GET /api/admin/environments` | — |
| `POST /api/admin/environments` | `{"key":"preview"}` |
| `PUT /api/admin/environments/{stage}/flags/{key}` | `{"enabled":true}` |
| `GET /api/admin/environments/{stage}/keys` | — |
| `POST /api/admin/environments/{stage}/keys` | `{"name":"checkout-service"}` |
| `DELETE /api/admin/environments/{stage}/keys/{id}` | — |

The issue response contains the service credential in `secret`. Save it to your microservice's secret store. A service reads its environment with:

```sh
curl -i -H "Authorization: Bearer $STAGEHAND_SERVICE_KEY" \
  http://localhost:8080/api/v1/environments/development/flags
```

The response contains `{"revision":2,"flags":{"NewCheckout":true}}` and an `ETag`. Send that tag in `If-None-Match` on your next request to receive `304` when the environment's flags have the same revision. A key for a different environment or a revoked key receives `401`.

## Microsoft Feature Management client

Reference [Client.csproj](../src/Client/Stagehand.Flags.csproj) or build a local package with `dotnet pack src/Client -c Release`. Register the provider in your service:

```csharp
using Stagehand.Flags;

builder.Services.AddStagehand(builder.Configuration.GetSection("Stagehand"));
```

The extension registers Microsoft Feature Management and replaces its default definition provider. Keep existing application calls to `IFeatureManager.IsEnabledAsync("NewCheckout")` and use the exact flag key. Existing `FeatureManagement` or `feature_management` settings provide local fallback. Under a custom local configuration section, move the definitions to one of the standard sections before enabling the adapter.

```json
{
  "Stagehand": {
    "BaseAddress": "https://flags.example.internal/",
    "Environment": "production",
    "RefreshInterval": "00:00:30"
  }
}
```

Supply the secret as `Stagehand__ServiceKey`, or supply a bearer credential accepted by your custom Access provider. The client starts a background refresh at service startup. Each service process keeps its last successful snapshot in memory. A restart during an outage falls back to local configuration until a refresh succeeds.

## Enable SSE

Set `Stagehand:UseServerSentEvents` to `true` in the microservice configuration. Keep `RefreshInterval` configured for periodic recovery. If a reverse proxy sits in front of the API, disable response buffering for the event route and allow an idle timeout longer than the heartbeat interval.

Other clients can connect using the same bearer credential as the snapshot:

```sh
curl -N -H "Authorization: Bearer $STAGEHAND_SERVICE_KEY" \
  http://localhost:8080/api/v1/environments/development/events
```

On `flags-changed`, fetch the environment snapshot. Also fetch a snapshot whenever you reconnect.
