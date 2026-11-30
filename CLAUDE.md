# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Restore and build
dotnet restore
dotnet build -c Release

# Run tests
dotnet test FastSharp.Tests/FastSharp.Tests.csproj -c Release

# Run a single test
dotnet test FastSharp.Tests/FastSharp.Tests.csproj -c Release --filter "FullyQualifiedName~<TestMethodName>"

# Build the sample project
dotnet build Samples/QuickStart/Api.csproj -c Release

# Run the sample app
dotnet run --project Samples/QuickStart/Api.csproj

# Publish the Native AOT smoke app, run it and call its endpoints
eng/aot-smoke.sh
```

## Architecture

FastSharp is a NuGet library for building ASP.NET Core Minimal APIs organized by **domain modules**. The framing is: **modules first, endpoints second, Native AOT first**. It does not generate CRUD endpoints, mappings or validators.

### Project layout

- **`FastSharp.Modules`** — core library: `Module` base class, `IEndpoint`, registration and mapping extensions
- **`FastSharp.Models`** — shared abstractions (`PagedResult<T>`)
- **`FastSharp.Generators`** — Roslyn source generator that emits a per-assembly `IFastSharpAssemblyRegistry`, used at startup to register and map modules and endpoints without reflection scanning
- **`FastSharp.Templates`** — published `dotnet new` template pack; `fastsharp-api` creates a runnable EF Core-backed example with optional Swagger UI
- **`FastSharp.Tests`** — integration tests using an in-memory test host; all behavior tests live here
- **`Samples/QuickStart`** — runnable sample app; `Api.http` contains executable sample requests
- **`Samples/AotSmoke`** — Native AOT app that `eng/aot-smoke.sh` publishes, runs and calls (CI job `aot-smoke`)
- **`skills/fastsharp`** — agent-neutral scaffolding skill for modules and endpoints

### Core model

A **module** (`Module`) defines a route group and composes endpoints:
- `ConfigureModule("/api/products", ...)` sets the route prefix and group-level conventions
- `Include<TEndpoint>()` registers an `IEndpoint` implementation on the module's route group
- Custom `IEndpoint` types implement `Map(RouteGroupBuilder app)` and are the behavioral unit

**Registration** (`DependencyInjection.cs`):
- `AddFastSharpEndpoints(assembly)` registers modules and endpoints from one or more assemblies; defaults to the entry assembly. It also calls `AddProblemDetails()`.
- `MapFastSharpEndpoints()` resolves registered modules and maps their route groups
- Both methods require the assembly to have a source-generated `IFastSharpAssemblyRegistry`; `FastSharp.Modules` delivers `FastSharp.Generators` as an analyzer. An assembly without a generated registry throws `InvalidOperationException`.

**Native AOT**:
- `FastSharp.Modules` has `IsAotCompatible=true`; IL2xxx/IL3xxx warnings are errors
- Generated code and the library register and resolve types through generic calls only
- Verify with `eng/aot-smoke.sh` (publish + run), not only with a build

### Key conventions

- Route prefixes must use a leading slash: `"/api"`, `"/products"`
- Authorization is wired through native Minimal API chaining, not through any FastSharp-specific abstraction
- Business rules belong in the consumer's domain; input checks are plain code returning `Results.ValidationProblem`
- Code comments and XML docs must be in English
- Documentation edits go to `docs/*.md` / `README.md` before XML doc changes, unless XML is specifically requested

## Branching and commits

- All PRs target `develop`, never `main`; `main` receives only release merges
- Branch naming: `feat/`, `fix/`, `docs/`, `chore/`, `style/` prefix with kebab-case description
- Commit format: `type(Scope): short description` (Conventional Commits, imperative mood, English)
- Allowed scopes: `Modules`, `Models`, `Generators`, `Tests`, `Sample`, `Docs`, `CI`
