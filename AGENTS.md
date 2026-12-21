# AGENTS.md

Guidance for AI coding agents (Claude Code, Codex, Copilot, etc.) working in this repository.
Read this first; the frontend has its own notes in [`Client/AGENTS.md`](Client/AGENTS.md).
`CLAUDE.md` files only import these `AGENTS.md` files, so edit the `AGENTS.md` versions.

## What this is

Internal IT asset management app: assets, stores, packages (transport between locations),
service cases, inventories, users synced from Entra ID, scheduled e-mail reports.

- Backend: .NET 10, ASP.NET Core Web API, EF Core (SQL Server), clean-architecture layers.
- Frontend: Angular 20 + Angular Material + MSAL (Entra ID) in `Client/`.
- Integrations: Microsoft Graph (user sync, e-mail), ServiceDesk Plus (outbox pattern), Intune MDM, Quartz jobs.

## Layout

| Project | Contents |
| --- | --- |
| `AssetManagement.Domain` | Entities and domain rules (`Entities/<Area>/`). No infrastructure dependencies. |
| `AssetManagement.Application` | One folder per use case: `<Area>/<UseCase>/{Handler,Request,Response}.cs`. Repository/service interfaces in `Common/Interfaces`, authorization in `Common/Authorization`. |
| `AssetManagement.Infrastructure` | EF Core (`Persistence/`), Graph e-mail, Entra identity, MDM, ServiceDesk, settings. |
| `AssetManagement.WebApi` | Controllers, auth, background jobs, exception handling, `appsettings*.json`. |
| `AssetManagement.Tests` | MSTest unit tests; `Builders/` for test data, `Fakes/` for test doubles. |
| `AssetManagement.WebApi.IntegrationTests` | MSTest + `WebApplicationFactory` on in-memory SQLite. |

## Conventions

- Business rules live in handlers and domain entities, never in controllers. Backend validation is authoritative even if the UI already filters.
- New handlers must be registered explicitly in `AssetManagement.Application/DependencyInjection.cs` (and new repositories/services in `AssetManagement.Infrastructure/DependencyInjection.cs`).
- Authorization: controllers use `[Authorize(Policy = AuthorizationPolicies.X)]`; role → permission mapping is in `Application/Common/Authorization/RolePermissions.cs`. Store-scoped roles are limited through `IUserAccessScopeResolver`.
- Operations that change asset state go through `IAssetOperationExecutor` (transaction + per-asset lock).
- Public types and members get XML doc comments (`/// <summary>`), like the existing code.
- Code, comments, API error messages and UI text are in English. Discussion with the maintainer is in Hungarian.
- Every behaviour change comes with tests (unit, and integration tests for new endpoints). Use the builders in `AssetManagement.Tests/Builders`.

## Build and test

```bash
dotnet build AssetManagement.slnx
dotnet test --solution AssetManagement.slnx        # Microsoft.Testing.Platform runner (set in global.json)
```

`global.json` pins SDK `10.0.402`. If only an older 10.0 SDK feature band is installed (e.g. the Ubuntu
`dotnet-sdk-10.0` apt package), temporarily remove the `sdk` block but keep the `test` block, run the
commands, then restore the file. Never commit that change.

## EF Core migrations

```bash
dotnet tool install --global dotnet-ef --version 10.0.10
dotnet ef migrations add <Name> -p AssetManagement.Infrastructure -s AssetManagement.WebApi -o Persistence/Migrations
```

- After generating, change the namespace of the new migration files to
  `DeathStar.Infrastructure.Persistence.Migrations` (historical name, used by all existing migrations and the model snapshot).
- Integration tests use SQLite, so SQL Server-specific SQL in migrations must not break them.
- Without Docker/SQL Server, migrations cannot be applied to a real database; say so instead of claiming they were verified.

## Test data gotchas

- Asset MAC and IMEI formats are validated in the domain (`Domain/Entities/Assets/AssetIdentifierFormat.cs`).
  Valid examples: MAC `AA:BB:CC:DD:EE:FF`, IMEI 15 digits.

## Deliberate decisions (do not report as bugs)

- `POST api/asset-movement` is intentionally `[AllowAnonymous]`.
- Service cases and packages are separate workflows: opening a service case never creates a package.
- Stores are never deleted in normal workflows.
- `Asset` has no `RowVersion`, `UpdateAsset`/`CreateAssetMovement` do not use the asset operation lock, and
  `Asset.UpdateDetails` can set any status. These are known and deferred; do not re-raise them in reviews.
- Asset list export is CSV only, generated client-side.

## Git

- No CI is configured; run the relevant tests locally before opening a PR.
- Do not commit secrets or real tenant/client IDs to `appsettings*.json` or `Client/src/environments`.
