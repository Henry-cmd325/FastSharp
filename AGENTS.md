# AGENTS.md

FastSharp is a lightweight, Native AOT first library for building APIs in C# and ASP.NET Core Minimal APIs.

Its main perspective is:

- **Modules** define the route group and the conventions their endpoints share
- **Endpoints** implement behavior as independent classes, one per use case
- **A source generator** registers modules and endpoints at compile time, so apps work with trimming and Native AOT

FastSharp does not generate CRUD endpoints, DTO mappings or validators. AI agents and developers write those explicitly.

This file is written for code agents that need to understand, modify, or extend the repository safely.

## What this repository contains

- `FastSharp.Modules`: core library for modules, endpoints and source-generated registration
- `FastSharp.Generators`: Roslyn source generator that emits a per-assembly `IFastSharpAssemblyRegistry`; packed inside `FastSharp.Modules`
- `FastSharp.Models`: small abstractions shared by consumers, such as `PagedResult<T>`; included transitively by `FastSharp.Modules`
- `FastSharp.Templates`: published `dotnet new` template pack containing the `fastsharp-api` project template
- `FastSharp.Tests`: behavior tests for registration, mapping and the template
- `Samples/QuickStart`: runnable sample app using an in-memory EF Core database
- `Samples/AotSmoke`: small Native AOT app that CI publishes, runs and calls (`eng/aot-smoke.sh`)
- `skills/fastsharp`: agent-neutral scaffolding skill for modules and endpoints

## Primary goals of the project

- Organize APIs by domain modules instead of technical layers
- Make modules the main composition unit and endpoints the main implementation unit
- Stay Native AOT safe: no runtime reflection scanning, no reflection-based mapping or JSON in the library
- Keep customization flexible by exposing native Minimal API convention builders (`IEndpointConventionBuilder` at module level and `RouteHandlerBuilder` at route level)

## Critical concepts

### Modules

- `FastSharp.Modules/Core/Module.cs`
- `Module` groups endpoints under a route prefix
- `ConfigureModule("/api", ...)` sets the base route group and exposes `IEndpointConventionBuilder` for shared metadata, policies, filters, and other module-level conventions
- `Include<T>()` adds an endpoint; it stores a generic factory so the trimmer keeps the endpoint constructor

### Endpoints

- `FastSharp.Modules/Core/IEndpoint.cs`
- `IEndpoint` is the implementation unit for endpoint behavior
- Implement `IEndpoint.Map(RouteGroupBuilder app)`
- Endpoints map on the module route group

### Registration and mapping

- `FastSharp.Modules/DependencyInjection.cs`
- `AddFastSharpEndpoints(...)` registers modules and endpoints from one or more assemblies through their generated registries, and calls `AddProblemDetails()`
- `MapFastSharpEndpoints(...)` resolves registered modules and maps their route groups
- If no assembly is supplied, the entry assembly is used (`Assembly.GetCallingAssembly()` is not supported under Native AOT)

### Native AOT rules

- `FastSharp.Modules` builds with `IsAotCompatible=true`; trim and AOT warnings (IL2xxx, IL3xxx) are errors
- Register types through generic calls (`AddTransient<T>()`, `GetRequiredService<T>()`), never through `System.Type` values
- A clean build is not proof: run `eng/aot-smoke.sh` to publish with Native AOT and call the running binary

## Important repository conventions

- Route prefixes should use a leading slash
  - Good: `"/api"`, `"/products"`
- Authorization should be applied through native Minimal API chaining
- Use English for comments and documentation text
- Register endpoints with `Include<T>()`
- Keep `docs/how-to-fastsharp.md` prominent as the main guide for project structure and adoption paths
- Keep changes minimal and aligned with the existing style

## Where to start, depending on the task

### If you need the public usage model

- `README.md`

### If you need project structure guidance

- `docs/how-to-fastsharp.md`

### If you need the architectural intent

- `docs/architecture.md`
- focus on domain modules, not controllers or technical layers

### If you need configuration and validation guidance

- `docs/customization.md`
- `docs/validation.md`

### If you need runtime mapping behavior

- `FastSharp.Modules/Core/Module.cs`
- `FastSharp.Modules/DependencyInjection.cs`
- `FastSharp.Modules/Registry/*.cs`
- `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`

### If you need a working consumer example

- `Samples/AotSmoke/` (Native AOT)
- `Samples/QuickStart/Program.cs`
- `Samples/QuickStart/Modules/Products/ProductsModule.cs`
- `Samples/QuickStart/Modules/Products/Endpoints/UpdateProductsStock.cs`
- `Samples/QuickStart/Api.http`

### If you need to scaffold modules or endpoints

- `skills/fastsharp/SKILL.md`
  - agent-neutral skill for convention-aware FastSharp scaffolding (`/fastsharp module|endpoint`); installable by consumers via `npx skills add Henry-cmd325/FastSharp`

### If you need expected behavior before editing core logic

- `FastSharp.Tests/FastSharpEndpointsTests.cs`
- `FastSharp.Tests/Modules/*.cs`

## Repository map for code agents

### Core library

- `FastSharp.Modules/DependencyInjection.cs`
  - registration and mapping entry points
- `FastSharp.Modules/Core/Module.cs`
  - module composition and route grouping
- `FastSharp.Modules/Core/IEndpoint.cs`
  - endpoint contract
- `FastSharp.Modules/Core/IFastModule.cs`
  - internal module mapping contract
- `FastSharp.Modules/Registry/*.cs`
  - registry contract, store and module invoker used by generated code
- `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`
  - emits the per-assembly registry

### Shared models

- `FastSharp.Models/PagedResult.cs`

### Tests

- `FastSharp.Tests/FastSharpEndpointsTests.cs`
  - verifies registration, mapping, module conventions and endpoint constructor injection
- `FastSharp.Tests/TemplateScaffoldingTests.cs`
  - packs the template and builds it for every database provider

### Sample apps

- `Samples/AotSmoke/`
  - Native AOT app checked by `eng/aot-smoke.sh` in CI
- `Samples/QuickStart/Modules/Products/`
  - module with explicit endpoints, a domain guard and input checks
- `Samples/QuickStart/Api.http`
  - executable sample requests

## Common agent tasks

### Change module discovery or mapping

Likely files:

- `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`
- `FastSharp.Modules/DependencyInjection.cs`
- `FastSharp.Modules/Core/Module.cs`
- tests in `FastSharp.Tests/`, then `eng/aot-smoke.sh`

### Improve documentation or examples

Likely files:

- `README.md`
- `docs/how-to-fastsharp.md`
- `docs/*.md`
- `Samples/QuickStart/*`

When updating docs, preserve the current perspective:

- modules first
- endpoints as implementations
- Native AOT first

## How to validate changes

- For behavior changes, run the tests in `FastSharp.Tests` and `eng/aot-smoke.sh`
- For sample changes, verify the sample project still builds and that `Samples/QuickStart/Api.http` remains aligned with the exposed routes
- For documentation-only changes, keep content consistent with the actual public API and sample code

## Known design expectations

- FastSharp is not controller-based; modules compose endpoints rather than handling requests directly
- Modules are the public structural concept; endpoints are the behavioral implementation concept
- Business rules belong in the consumer's domain; FastSharp does not provide a validation framework

## Best first reads for an agent

1. `README.md`
2. `FastSharp.Modules/Core/Module.cs`
3. `FastSharp.Modules/DependencyInjection.cs`
4. `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`
5. `Samples/AotSmoke/`
6. `FastSharp.Tests/FastSharpEndpointsTests.cs`
