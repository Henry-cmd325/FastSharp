# FastSharp Skill Reference

Use this file as the standalone FastSharp reference when scaffolding consumer projects. It must not depend on files from the FastSharp repository being present in the target app.

## Public usage model

- FastSharp is a lightweight, Native AOT first C# ASP.NET Core Minimal APIs library.
- The mental model is **modules first, endpoints as implementations**.
- Install `FastSharp.Modules` for the module and endpoint framework; it brings `FastSharp.Models` (shared abstractions such as `PagedResult<T>`) transitively.
- FastSharp does not generate CRUD endpoints, DTO mappings or validators.

Source: `README.md`

## Project structure

- Start simple; FastSharp does not require one fixed folder layout.
- Small apps can keep `Modules/`, data access, DTOs, endpoints, and `Program.cs` in one project.
- Growing apps can group modules under an infrastructure or feature area while keeping one deployable API.
- Advanced apps can move domains into separate assemblies and pass those assemblies to FastSharp registration/mapping.
- Keep module-local code close together: module class, `Endpoints/`, `Dtos/`, and related request/response contracts.

```text
MyApi/
├── Modules/
│   └── Products/
│       ├── ProductsModule.cs
│       ├── Endpoints/
│       └── Dtos/
├── Data/
└── Program.cs
```

Source: `docs/how-to-fastsharp.md`

## Architecture intent

- A module represents a domain or feature boundary and inherits from `Module`.
- A module composes routes and conventions; it should not become a controller, service, or request handler.
- `IEndpoint` classes implement behavior through `Map(RouteGroupBuilder app)`; one class per use case.
- Endpoints are mapped on the module route group.
- `Include<TEndpoint>()` adds an endpoint to a module.
- Endpoints are created through DI when the module is mapped: constructor parameters suit singleton services; per-request services (such as a `DbContext`) belong in the handler parameters.

Source: `docs/architecture.md`, `FastSharp.Modules/Core/Module.cs`

## Validation and business rules

- Business rules belong in the domain, as guards in constructors and methods, so no caller can skip them.
- Simple input checks (required fields, ranges) stay in the endpoint as plain code returning `Results.ValidationProblem(...)`.
- `AddFastSharpEndpoints()` calls `AddProblemDetails()`, so `ValidationProblem` responses serialize under Native AOT.

Source: `docs/validation.md`

## Source-generated registry (self-contained)

FastSharp resolves module and endpoint metadata through a source-generated registry, not runtime reflection scanning. The source generator emits a per-assembly `IFastSharpAssemblyRegistry` that registers each module and endpoint with a generic call (`AddTransient<T>()`) and registers itself through a `ModuleInitializer`. `AddFastSharpEndpoints(...)` and `MapFastSharpEndpoints(...)` use that registry. `FastSharp.Modules` delivers the generator as an analyzer, so normal package consumers should not add a separate `FastSharp.Generators` reference.

Consequence: every assembly containing FastSharp modules or endpoints must reference `FastSharp.Modules` so the analyzer generates its registry. Otherwise startup throws `InvalidOperationException`. With no arguments, FastSharp uses the entry assembly; if a module lives in a different assembly than `Program.cs`, pass that assembly to both methods.

Source: `docs/assembly-scanning.md`, `docs/ADR/001-registry-lifecycle.md`

## Native AOT program

```csharp
using System.Text.Json.Serialization;
using FastSharp.Modules;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
builder.Services.AddFastSharpEndpoints();

var app = builder.Build();
app.MapFastSharpEndpoints();
app.Run();

[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(CreateProductRequest))]
internal partial class AppJsonContext : JsonSerializerContext;
```

Project file: `<PublishAot>true</PublishAot>`.

Source: `Samples/AotSmoke/`

## Module and endpoint sample

```csharp
public sealed class ProductsModule : Module
{
    public ProductsModule()
    {
        ConfigureModule("/api", group => group.WithTags("Products"));
        Include<CreateProduct>();
    }
}

public sealed record CreateProductRequest(string Name, decimal Price);

public sealed record ProductDto(int Id, string Name, decimal Price)
{
    public static ProductDto From(Product product) => new(product.Id, product.Name, product.Price);
}

public sealed class CreateProduct(ProductStore store) : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapPost("/products", (CreateProductRequest request) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = ["Name is required."] });
            }

            var product = store.Add(new Product(request.Name, request.Price)); // the constructor guards the business rules
            return Results.Created($"/api/products/{product.Id}", ProductDto.From(product));
        });
    }
}
```

Final route: `POST /api/products`.

Source: `Samples/QuickStart/Modules/Products/`

## Minimal Checks

- Module prefixes and endpoint templates use leading slashes.
- Modules define the route group and conventions; endpoints implement behavior.
- Endpoints are included with `Include<TEndpoint>()` and map on the module route group.
- DTOs are mapped explicitly and listed in the app's `JsonSerializerContext`.
- Business rules are domain guards; input checks are plain code in the endpoint.
- Every assembly containing FastSharp modules or endpoints references `FastSharp.Modules`; normal consumers do not reference `FastSharp.Generators` separately.
- Native AOT apps are checked by publishing with `PublishAot=true` and running the binary, not only by building.
- Generated comments and XML docs are in English.
