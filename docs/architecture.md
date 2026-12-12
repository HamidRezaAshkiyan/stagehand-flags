# Architecture

Flag Switch deploys one ASP.NET Core process with one SQL Server database. The host composes three modules. Each module builds as its own project and has domain, application, and presentation code. SQL-backed modules also have infrastructure adapters.

| Project | Owns |
|---|---|
| `Modules/FeatureFlags` | Flag rules, environments, state, admin flag API, snapshots and SSE. Its application ports are implemented by its SQL adapter. |
| `Modules/Identity` | Authentication policies, admin sign-in, service credentials and key management. Its SQL adapter owns Identity and service-key data. |
| `Modules/Dashboard` | Dashboard view state and use cases, with Razor Pages and static assets as presentation. It delegates storage and authentication to the other modules through contracts. |
| `Contracts` | Cross-module interfaces, DTOs and typed application results. All three modules reference this project. |
| `Web` | Composition, middleware, startup and the deployment migration assembly. |
| `Client` | Microsoft Feature Management provider, running in consuming services. |

Modules reference Contracts and have no project references to one another. Inside a module, presentation calls application services, and application code depends on domain rules and ports. Infrastructure implements those ports.

Feature Flags and Identity use separate EF Core contexts at runtime. The host keeps the original consolidated migration model and migration IDs so databases created by earlier releases can upgrade in place. Maintain the deployment model alongside changes to either runtime model. The database retains its existing foreign key from service keys to environments. Identity validates environment existence through the `IEnvironmentCatalog` port.

Flag writes and snapshot reads coordinate using transaction-owned SQL locks. A snapshot revision and its flag values describe the same committed state. Expected failures return `Result<T>` and become HTTP problem details or dashboard validation messages.

## Replace built-in Identity

In the host composition root, replace `AddBuiltInAccess`, `MapBuiltInAccess`, and `InitializeBuiltInAccess` with your provider. Register authentication schemes and the `AccessPolicies.AdminApi` and `AccessPolicies.Dashboard` policies with the claims your system requires.

Register `IServiceAccess` to validate environment-scoped bearer credentials for both snapshots and SSE. Register `IServiceKeys` for the dashboard's credential lifecycle, and `IDashboardSession` for its sign-in and sign-out actions. For an external redirect flow, adapt the Dashboard login page to challenge your provider. The Dashboard flag grid and Feature Flags use cases remain independent of the selected authentication implementation.

## SSE delivery

The stream sends `flags-changed` with the current revision when a client connects and whenever the committed SQL revision changes. The server samples the revision and rechecks authorization every two seconds per open stream. Idle connections receive heartbeats about every 15 seconds. Each replica reads the same SQL state, so delivery requires only SQL Server. Budget two lightweight database lookups per streaming connection every two seconds.

The client treats events as refresh hints. It fetches the normal conditional snapshot after connecting and when a flag changes, reconnects with backoff, and continues polling on the configured interval. Missed events are recovered through the snapshot. SSE is opt-in in the client.
