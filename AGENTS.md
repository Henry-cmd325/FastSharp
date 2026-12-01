# AGENTS.md

FastSharp is a lightweight, Native AOT first library for building APIs in C# and ASP.NET Core Minimal APIs.

Its main perspective is:

- **Endpoints** (`IEndpoint`, static `Map`) implement behavior, one per use case
- **Endpoint groups** are static classes with a plain `MapGroup` call that set an area's prefix and conventions
- **The namespace tree is the route tree**: an endpoint maps into the closest group above its namespace
- **A source generator** writes the mapping code at compile time and reports convention mistakes as diagnostics (FS001–FS004), so apps work with trimming and Native AOT

FastSharp does not generate CRUD endpoints, DTO mappings or validators. AI agents and developers write those explicitly.

This file is written for code agents that need to understand, modify, or extend the repository safely.

## What this repository contains

- `FastSharp.Modules`: core library: `IEndpoint`, `MapFastSharpEndpoints` and the registry contract used by generated code
- `FastSharp.Generators`: Roslyn source generator that emits a per-assembly `IFastSharpAssemblyRegistry` and the FS diagnostics; packed inside `FastSharp.Modules`
- `FastSharp.Templates`: published `dotnet new` template pack containing the `fastsharp-api` project template
- `FastSharp.Tests`: behavior tests for mapping, generator tests for the diagnostics, and template tests
- `FastSharp.Tests.ExternalEndpoints`: class library with endpoints, used to test mapping more than one assembly
- `Samples/QuickStart`: runnable sample app using an in-memory EF Core database
- `Samples/AotSmoke` (+ `Samples/AotSmoke.Library`): small Native AOT app, with endpoints from a second assembly, that CI publishes, runs and calls (`eng/aot-smoke.sh`)
- `Samples/AotSmoke.Tests`: `WebApplicationFactory<Program>` tests for AotSmoke, the way consumers test their APIs (a test project that also runs the generator)
- `skills/fastsharp`: agent-neutral scaffolding skill for endpoint groups and endpoints

## Primary goals of the project

- Organize APIs as vertical slices grouped by namespace, instead of technical layers
- Keep the public API tiny: `IEndpoint` and `MapFastSharpEndpoints`; everything else is plain Minimal API code
- Stay Native AOT safe: no runtime reflection scanning, no reflection-based mapping or JSON in the library
- Catch convention mistakes at build time, not at runtime

## Critical concepts

### Endpoints

- `FastSharp.Modules/IEndpoint.cs`
- `IEndpoint` declares `static abstract void Map(IEndpointRouteBuilder app)`; endpoints have no instance, so services are handler parameters

### Endpoint groups

- No library type: a group is any static class with `public static RouteGroupBuilder Map(IEndpointRouteBuilder parent)`
- The generator finds groups by that shape, nests them by namespace, and maps each endpoint into the closest group above its namespace (root when none); one group per namespace

### Mapping

- `FastSharp.Modules/EndpointRouteBuilderExtensions.cs`
- `MapFastSharpEndpoints(params Assembly[])` runs the generated registry of each assembly; with no arguments it uses the assembly named by `IHostEnvironment.ApplicationName` (correct under `WebApplicationFactory`), else the entry assembly (`Assembly.GetCallingAssembly()` is not supported under Native AOT)
- `FastSharp.Modules/Registry/FastSharpRegistryAttribute.cs`: the generator points to the registry with `[assembly: FastSharpRegistry(typeof(...))]`; the type is annotated for the trimmer
- Nothing is registered in DI; apps call `AddProblemDetails()` themselves

### Diagnostics

- `FastSharp.Generators/Diagnostics.cs`: FS001 (two groups in a namespace), FS002 (near-miss group), FS003 (duplicate route), FS004 (endpoint that cannot be mapped)

### Native AOT rules

- `FastSharp.Modules` builds with `IsAotCompatible=true`; trim and AOT warnings (IL2xxx, IL3xxx) are errors
- Generated code calls every `Map` directly; the only `System.Type` use is the annotated registry attribute
- A clean build is not proof: run `eng/aot-smoke.sh` to publish with Native AOT and call the running binary

## Important repository conventions

- Route prefixes should use a leading slash
  - Good: `"/api"`, `"/products"`
- Authorization should be applied through native Minimal API chaining
- Use English for comments and documentation text
- Never add a registration list: the namespace places an endpoint
- Keep `docs/how-to-fastsharp.md` prominent as the main guide for project structure and adoption paths
- Keep changes minimal and aligned with the existing style

## Where to start, depending on the task

### If you need the public usage model

- `README.md`

### If you need project structure guidance

- `docs/how-to-fastsharp.md`

### If you need the architectural intent

- `docs/architecture.md`
- focus on namespace-based groups and slices, not controllers or technical layers

### If you need configuration and validation guidance

- `docs/customization.md`
- `docs/validation.md`

### If you need runtime mapping behavior

- `FastSharp.Modules/EndpointRouteBuilderExtensions.cs`
- `FastSharp.Modules/Registry/*.cs`
- `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`

### If you need a working consumer example

- `Samples/AotSmoke/` (Native AOT)
- `Samples/QuickStart/Program.cs`
- `Samples/QuickStart/Features/Products/ProductsGroup.cs`
- `Samples/QuickStart/Features/Products/UpdateProductStock/UpdateProductStock.cs`
- `Samples/QuickStart/Api.http`

### If you need to scaffold groups or endpoints

- `skills/fastsharp/SKILL.md`
  - agent-neutral skill for convention-aware FastSharp scaffolding (`/fastsharp group|endpoint`); installable by consumers via `npx skills add Henry-cmd325/FastSharp`

### If you need expected behavior before editing core logic

- `FastSharp.Tests/FastSharpEndpointsTests.cs`
- `FastSharp.Tests/GeneratorTests.cs`
- `FastSharp.Tests/Api/**/*.cs`

## Repository map for code agents

### Core library

- `FastSharp.Modules/EndpointRouteBuilderExtensions.cs`
  - mapping entry point
- `FastSharp.Modules/IEndpoint.cs`
  - endpoint contract
- `FastSharp.Modules/Registry/*.cs`
  - registry contract and the assembly attribute used by generated code
- `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`
  - finds groups and endpoints, nests them by namespace, emits the per-assembly registry
- `FastSharp.Generators/Diagnostics.cs`
  - FS001–FS004

### Tests

- `FastSharp.Tests/FastSharpEndpointsTests.cs`
  - verifies mapping by namespace, nested groups, group conventions and several assemblies
- `FastSharp.Tests/GeneratorTests.cs`
  - runs the generator on small programs and checks the generated code and FS diagnostics
- `FastSharp.Tests/TemplateScaffoldingTests.cs`
  - packs the template and builds it for every database provider

### Sample apps

- `Samples/AotSmoke/`
  - Native AOT app checked by `eng/aot-smoke.sh` in CI
- `Samples/QuickStart/Features/Products/`
  - a group and one slice per use case, with a domain guard and input checks
- `Samples/QuickStart/Api.http`
  - executable sample requests

## Common agent tasks

### Change discovery or mapping

Likely files:

- `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`
- `FastSharp.Generators/Diagnostics.cs`
- `FastSharp.Modules/EndpointRouteBuilderExtensions.cs`
- tests in `FastSharp.Tests/`, then `eng/aot-smoke.sh`

### Improve documentation or examples

Likely files:

- `README.md`
- `docs/how-to-fastsharp.md`
- `docs/*.md`
- `Samples/QuickStart/*`

When updating docs, preserve the current perspective:

- the namespace tree is the route tree
- endpoints as slices, groups as plain `MapGroup`
- Native AOT first

## How to validate changes

- For behavior changes, run the tests in `FastSharp.Tests` and `eng/aot-smoke.sh`
- For sample changes, verify the sample project still builds and that `Samples/QuickStart/Api.http` remains aligned with the exposed routes
- For documentation-only changes, keep content consistent with the actual public API and sample code

## Known design expectations

- FastSharp is not controller-based; endpoints are static slices, groups only configure route groups
- The namespace is the structural concept; endpoints are the behavioral concept
- Business rules belong in the consumer's domain; FastSharp does not provide a validation framework

## Best first reads for an agent

1. `README.md`
2. `docs/architecture.md`
3. `FastSharp.Generators/FastSharpEndpointDiscoveryGenerator.cs`
4. `FastSharp.Modules/EndpointRouteBuilderExtensions.cs`
5. `Samples/AotSmoke/`
6. `FastSharp.Tests/FastSharpEndpointsTests.cs`
