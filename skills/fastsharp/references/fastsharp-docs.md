# FastSharp Skill Reference

Use this file as the standalone FastSharp reference when scaffolding consumer projects. It must not depend on files from the FastSharp repository being present in the target app.

## Public usage model

- FastSharp is a lightweight, Native AOT first C# ASP.NET Core Minimal APIs library.
- The mental model is **the namespace tree is the route tree**: endpoints map into the closest endpoint group above their namespace, at compile time.
- Install `FastSharp.Modules`. Its only public type for consumers is `IEndpoint`, plus the `MapFastSharpEndpoints` extension.
- FastSharp does not generate CRUD endpoints, DTO mappings, validators or paging types.

Source: `README.md`

## Project structure

```text
MyApi/
├── Features/
│   ├── FeaturesGroup.cs          // optional: "/api" + shared conventions
│   └── Products/
│       ├── ProductsGroup.cs      // "/products"
│       ├── CreateProduct/
│       │   └── CreateProduct.cs  // POST /api/products
│       └── Shared/
│           └── ProductDto.cs     // used by several slices; no endpoints, no group
├── Health.cs                     // no group above: GET /health
└── Program.cs
```

Source: `docs/how-to-fastsharp.md`

## Rules the generator applies

1. An endpoint maps into the group in its own namespace or the closest enclosing one.
2. Groups nest by namespace the same way.
3. No group above: the endpoint maps on the application.
4. One group per namespace.
5. The namespace decides, not the folder.

Diagnostics: FS001 two groups in one namespace (error); FS002 a static class that looks like a group but has the wrong `Map` signature (warning, ignored); FS003 two endpoints with the same HTTP method and route (error); FS004 an `IEndpoint` that is abstract, generic or private (error).

Source: `docs/architecture.md`

## Validation and business rules

- Business rules belong in the domain, as guards in constructors and methods, so no caller can skip them.
- Simple input checks (required fields, ranges) stay in the endpoint as plain code returning `Results.ValidationProblem(...)`.
- `Program.cs` calls `builder.Services.AddProblemDetails()`, so `ValidationProblem` responses serialize under Native AOT.

Source: `docs/validation.md`

## More than one assembly

The generator writes, per assembly, the code that maps its groups and endpoints. `MapFastSharpEndpoints()` with no arguments maps the app's own assembly (found through `IHostEnvironment.ApplicationName`, so it also works under `WebApplicationFactory<Program>`). A test project that references the API project needs no extra setup. When a class library also has endpoints, pass every assembly, including the app's own: `app.MapFastSharpEndpoints(typeof(Program).Assembly, typeof(BillingGroup).Assembly)`. An assembly that does not reference `FastSharp.Modules` throws `InvalidOperationException`.

Source: `docs/assembly-scanning.md`

## Native AOT program

```csharp
using System.Text.Json.Serialization;
using FastSharp.Modules;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<ProductStore>();

var app = builder.Build();
app.MapFastSharpEndpoints();
app.Run();

[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(CreateProductRequest))]
internal partial class AppJsonContext : JsonSerializerContext;
```

Project file: `<PublishAot>true</PublishAot>`.

Source: `Samples/AotSmoke/`

## Group and endpoint sample

```csharp
namespace MyApi.Features.Products;

public static class ProductsGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/api/products").WithTags("Products");
}
```

```csharp
using FastSharp.Modules;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MyApi.Features.Products.CreateProduct;

public sealed record CreateProductRequest(string Name, decimal Price);

public sealed class CreateProduct : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/", Handle).WithDescription("Creates a product.");

    private static Results<Created<ProductDto>, ValidationProblem> Handle(CreateProductRequest request, ProductStore store)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = ["Name is required."] });
        }

        var product = store.Add(new Product(request.Name, request.Price)); // the constructor guards the business rules
        return TypedResults.Created($"/api/products/{product.Id}", ProductDto.From(product));
    }
}
```

Final route: `POST /api/products`.

Source: `Samples/QuickStart/Features/Products/`

## Minimal Checks

- Group prefixes and endpoint templates use leading slashes; slice routes are relative to their group.
- Each slice is in its own namespace below its area's group; each area has at most one group.
- Endpoints take services as handler parameters, never through a constructor.
- DTOs are mapped explicitly and listed in the app's `JsonSerializerContext`.
- Business rules are domain guards; input checks are plain code in the endpoint.
- The build has no FS diagnostics.
- Every assembly containing FastSharp groups or endpoints references `FastSharp.Modules`; normal consumers do not reference `FastSharp.Generators` separately.
- Native AOT apps are checked by publishing with `PublishAot=true` and running the binary, not only by building.
- Generated comments and XML docs are in English.
