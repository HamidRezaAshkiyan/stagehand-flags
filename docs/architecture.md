# Architecture

Stagehand follows the [Ardalis Clean Architecture](https://github.com/ardalis/CleanArchitecture) project structure. The application runs in one ASP.NET Core process and uses one SQL Server database.

| Project | Owns |
|---|---|
| `Stagehand.Core` | Domain types, flag and credential rules, and shared results and contracts. |
| `Stagehand.UseCases` | Flag management and delivery, service credential workflows, and ports for persistence. |
| `Stagehand.Infrastructure` | EF Core repositories, SQL migrations, and the built-in ASP.NET Core Identity implementation. |
| `Stagehand.Web` | Composition, Razor Pages, and HTTP actions built with [Ardalis.ApiEndpoints](https://github.com/ardalis/ApiEndpoints). Each action has its own endpoint class. |
| `Stagehand.Flags` | Microsoft Feature Management provider, running in consuming services. |

Core has no project dependencies. UseCases depends on Core. Infrastructure implements the inner layers' contracts. Web connects the application, infrastructure, and presentation. The dashboard and API invoke the same use cases.

The SQL schema and migration IDs are preserved. A single EF Core context owns the model and migration history. Snapshot revisions and values describe the same committed state through transaction-owned SQL locks. Expected failures return `Result<T>` and become HTTP problem details or dashboard validation messages.

## Replace built-in Identity

In the Web composition root, replace `AddBuiltInAccess` and `InitializeBuiltInAccess` with your provider. Register authentication schemes and the `AccessPolicies.AdminApi` and `AccessPolicies.Dashboard` policies with the claims your system requires.

Register `IServiceAccess` to validate environment-scoped bearer credentials for both snapshots and SSE. Register `IServiceKeys` for service credential management, `IDashboardSession` for dashboard sign-in and sign-out, and `IAdminSession` for the built-in API login route. External redirect flows can replace the login actions while using the same flag use cases and authorization policies.

## SSE delivery

The stream sends `flags-changed` with the current revision when a client connects and whenever the committed SQL revision changes. The server samples the revision and rechecks authorization every two seconds per open stream. Idle connections receive heartbeats about every 15 seconds. Each replica reads the same SQL state, so delivery requires only SQL Server. Budget two lightweight database lookups per streaming connection every two seconds.

The client treats events as refresh hints. It fetches the normal conditional snapshot after connecting and when a flag changes, reconnects with backoff, and continues polling on the configured interval. Missed events are recovered through the snapshot. SSE is opt-in in the client.
