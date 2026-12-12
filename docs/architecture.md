# Architecture

Flag Switch is a modular monolith with three logical modules. The projects enforce the main dependency direction. Core owns domain records, application operations, ports, and the typed result pattern. SQL implements storage. Web composes the modules and exposes HTTP and Razor Pages entry points. Client runs in consuming services.

| Module | Responsibility |
|---|---|
| Flags | Environment and flag lifecycle, toggle values, and consistent snapshot revisions |
| Access | Admin authentication and authorization, service credential validation, and local key management |
| Delivery | Authorized snapshot reads and HTTP conditional response handling |

Domain failures return `Result<T>` and map to HTTP problem details or dashboard validation messages. Unexpected infrastructure faults use the host's exception handling. SQL transactions serialize flag writes with a database application lock. Snapshot reads take a shared lock while reading the revision and values, so the ETag and body describe the same database state. Revocation checks run before conditional snapshot responses.

## Use your own Access provider

The composition root is [Program.cs](../src/Web/Program.cs). The built-in Access integration lives in [AccessModule.cs](../src/Web/AccessModule.cs). To replace it:

1. Register your authentication schemes and handlers and define the existing `AccessPolicies.AdminApi` and `AccessPolicies.Dashboard` policies with the claims or authorization requirements your system uses. The dashboard policy applies to both reads and form submissions. The admin API policy applies to its entire route group.
2. Implement and register `IServiceAccess`. Delivery passes it the environment key and bearer credential. Validate the token's signature, issuer, audience, and environment scope as applicable to your system. You can also keep the built-in validator and service keys while replacing only admin authentication.
3. Register `IServiceKeys` if you keep the key-management API and dashboard controls. You can reuse the SQL-backed implementation with your admin auth, or adapt these entry points to your credential lifecycle and supply an implementation that delegates to your system.
4. Replace the built-in login mapping and bootstrap call with your provider's setup. If your dashboard uses an OIDC redirect or an upstream session, replace the built-in Login Razor Page and its sign-out form with your provider's login and logout actions. The flag grid and admin handlers already use authorization policies at their entry points.

Flags and Delivery keep their existing application logic when you change authentication. The initial SQL migration includes the built-in Identity tables, which a custom provider can leave unused.
