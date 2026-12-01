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

FastSharp is a NuGet library for building ASP.NET Core Minimal APIs organized by **namespace**. The framing is: **Minimal APIs, organized by namespace and mapped at compile time; Native AOT first**. It does not generate CRUD endpoints, mappings, validators or paging types.

### Project layout

- **`FastSharp.Modules`** — core library: `IEndpoint`, `MapFastSharpEndpoints`, and the registry contract used by generated code
- **`FastSharp.Generators`** — Roslyn source generator that emits a per-assembly `IFastSharpAssemblyRegistry` (found through `[assembly: FastSharpRegistry]`) and the FS001–FS004 diagnostics
- **`FastSharp.Templates`** — published `dotnet new` template pack; `fastsharp-api` creates a runnable EF Core-backed example with optional Swagger UI
- **`FastSharp.Tests`** — integration tests using an in-memory test host; all behavior tests live here
- **`Samples/QuickStart`** — runnable sample app; `Api.http` contains executable sample requests
- **`Samples/AotSmoke`** (+ `Samples/AotSmoke.Library`) — Native AOT app, with endpoints from a second assembly, that `eng/aot-smoke.sh` publishes, runs and calls (CI job `aot-smoke`)
- **`Samples/AotSmoke.Tests`** — `WebApplicationFactory<Program>` tests for AotSmoke, the way consumers test their APIs; it runs the generator and has `InternalsVisibleTo` from AotSmoke, with CS0436 as an error
- **`FastSharp.Tests.ExternalEndpoints`** — class library with endpoints, for multi-assembly tests
- **`skills/fastsharp`** — agent-neutral scaffolding skill for endpoint groups and endpoints

### Core model

- An **endpoint** implements `IEndpoint` with `public static void Map(IEndpointRouteBuilder app)`. It has no instance; services are handler parameters.
- An **endpoint group** is a static class with `public static RouteGroupBuilder Map(IEndpointRouteBuilder parent)` (plain `MapGroup`). The generator finds it by that shape; there is no attribute or interface.
- An endpoint maps into the group in its own or the closest enclosing namespace; groups nest the same way; with no group above, it maps at the root. One group per namespace.

**Mapping** (`EndpointRouteBuilderExtensions.cs`):
- `MapFastSharpEndpoints(params Assembly[])` runs each assembly's generated registry; with no arguments it uses the assembly named by `IHostEnvironment.ApplicationName` (correct under `WebApplicationFactory`), else the entry assembly. An assembly without a generated registry throws `InvalidOperationException`.
- Nothing is registered in DI; apps call `AddProblemDetails()` themselves.

**Diagnostics** (`FastSharp.Generators/Diagnostics.cs`): FS001 two groups in a namespace, FS002 near-miss group, FS003 duplicate route, FS004 endpoint that cannot be mapped.

**Native AOT**:
- `FastSharp.Modules` has `IsAotCompatible=true`; IL2xxx/IL3xxx warnings are errors
- Generated code calls every `Map` directly; the registry type is reached through an attribute annotated for the trimmer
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
- Allowed scopes: `Modules`, `Generators`, `Tests`, `Sample`, `Docs`, `CI`
