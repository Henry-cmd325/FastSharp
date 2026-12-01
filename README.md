# FastSharp

[![NuGet](https://img.shields.io/nuget/v/FastSharp.Modules?logo=nuget)](https://www.nuget.org/packages/FastSharp.Modules)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
[![Publish NuGet packages](https://github.com/Henry-cmd325/FastSharp/actions/workflows/nuget-publish.yml/badge.svg)](https://github.com/Henry-cmd325/FastSharp/actions/workflows/nuget-publish.yml)
[![Stars](https://img.shields.io/github/stars/Henry-cmd325/FastSharp?logo=github&style=flat)](https://github.com/Henry-cmd325/FastSharp)

**FastSharp** is a lightweight library for building APIs in C# and ASP.NET Core (Minimal APIs): **Minimal APIs, organized by namespace and mapped at compile time.**

You write endpoints, one per use case, and plain `MapGroup` groups. The namespace of each endpoint decides which group it belongs to, so the namespace tree of your code is the route tree of your API. FastSharp is **Native AOT first**: a source generator writes all the mapping code at compile time, so there is no reflection scanning at runtime and apps publish with `PublishAot=true` and no trim warnings.

---

## Why FastSharp?

Minimal APIs are flexible, but as your project grows they often become:

- Repetitive
- Unstructured
- Hard to scale

FastSharp solves this with a simple model:

- **Endpoints (`IEndpoint`)** → one use case each, with a static `Map` method and no constructor
- **Endpoint groups** → plain `MapGroup` calls that set the prefix and conventions of an area
- **Namespaces** → decide which group each endpoint goes into; nothing to register by hand
- **A source generator** → maps everything at compile time and reports mistakes (such as two endpoints on one route) as build errors

No controllers. No registration lists. No runtime scanning.

---

## Installation

Create a new FastSharp API with the published template:

```bash
dotnet new install FastSharp.Templates
dotnet new fastsharp-api -n MyApi --Database InMemory --EnableSwagger true
cd MyApi
dotnet run
```

The `fastsharp-api` template scaffolds an EF Core-backed products area (a `ProductsGroup` and one slice per use case) and a selectable provider (`InMemory`, `SqlServer`, `Postgres`, or `MySql`).

Or add FastSharp to an existing Minimal API project:

```bash
dotnet add package FastSharp.Modules
```

`FastSharp.Modules` is the core package. It includes the source generator, so you do not add a separate generator reference.

⚠️ FastSharp is currently in **beta**. APIs may change between versions.

---

## Agent Skill

FastSharp includes an agent skill for scaffolding endpoint groups and endpoints while keeping project conventions visible.

Install it from this repository with the Skills CLI:

```bash
npx skills add Henry-cmd325/FastSharp
```

Use it with:

```text
/fastsharp group
/fastsharp endpoint
```

---

## Quick Start

**1. An endpoint group**

```csharp
// Features/Products/ProductsGroup.cs
namespace MyApi.Features.Products;

public static class ProductsGroup
{
    // Prefix and conventions shared by every endpoint in this namespace and below.
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/api/products").WithTags("Products");
}
```

**2. An endpoint**

```csharp
// Features/Products/GetProduct/GetProduct.cs
using FastSharp.Modules;

namespace MyApi.Features.Products.GetProduct;

public sealed record ProductDto(int Id, string Name);

public sealed class GetProduct : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/{id:int}", (int id, ProductStore store) =>
            store.Find(id) is { } product
                ? Results.Ok(new ProductDto(product.Id, product.Name))
                : Results.NotFound());
}
```

`GetProduct` lives in a namespace below `ProductsGroup`, so it maps inside that group: `GET /api/products/{id}`. There is nothing to register. `Map` is static, so endpoints take their services as handler parameters, resolved for each request.

**3. Program.cs (Native AOT)**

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

// Native AOT has no reflection-based JSON: list every request and response type here.
[JsonSerializable(typeof(ProductDto))]
internal partial class AppJsonContext : JsonSerializerContext;
```

And in the project file:

```xml
<PublishAot>true</PublishAot>
```

`AddProblemDetails()` lets `Results.ValidationProblem(...)` responses serialize under Native AOT without extra setup.

> **More than one assembly:** With no arguments, `MapFastSharpEndpoints()` maps the app's **own assembly** (the project that contains `Program.cs`), also under `WebApplicationFactory<Program>` in HTTP tests. If endpoints also live in class libraries, list every assembly, for example `MapFastSharpEndpoints(typeof(Program).Assembly, typeof(BillingGroup).Assembly)`. See [Mapping more than one assembly](docs/assembly-scanning.md).

---

## Validation and business rules

FastSharp does not ship a validation framework.

- **Business rules** belong in the domain, as guards in constructors and methods (for example, "stock cannot go below zero"). No caller can skip them.
- **Simple input checks** (a required field, a range) stay at the API edge as plain code in the endpoint, returning `Results.ValidationProblem(...)`.

See [Validation](docs/validation.md).

---

## 🆚 How FastSharp differs from FastEndpoints

FastEndpoints focuses on building endpoints with a structured, opinionated approach.

FastSharp focuses on organizing APIs by namespace, with as little framework as possible:

- **Namespaces decide the route tree**; groups are plain `MapGroup` calls
- **Endpoints (`IEndpoint`)** are plain Minimal API handlers, one per use case
- **Native AOT first**, with compile-time mapping and build-time checks
- **Closer to Minimal APIs**, with less framework overhead

**When to choose each:**

- Choose **FastEndpoints** if you want a more opinionated endpoint-centric framework with built-in pipeline features.
- Choose **FastSharp** if you want plain Minimal APIs with a vertical slice layout that the compiler maps and checks for you.

---

## Architecture

The namespace tree is the route tree:

```
MyApi/
└── Features/
    ├── FeaturesGroup.cs          // "/api" (optional)
    ├── Products/
    │   ├── ProductsGroup.cs      // "/products"
    │   ├── GetProduct/           // GET  /api/products/{id}
    │   ├── CreateProduct/        // POST /api/products
    │   └── Shared/               // DTOs shared by the slices
    └── Orders/
        ├── OrdersGroup.cs
        └── ...
```

1. An endpoint maps into the endpoint group in its own namespace, or the closest one above it.
2. Groups nest the same way.
3. With no group above it, an endpoint maps on the application.
4. One group per namespace; the namespace decides, not the folder.

The generator reports mistakes as build diagnostics: two groups in one namespace (FS001), a class that looks like a group but has the wrong signature (FS002), two endpoints on the same route (FS003), and an endpoint that cannot be mapped (FS004). See [Architecture](docs/architecture.md).

---

## Requirements

- .NET 10 or higher
- ASP.NET Core Minimal APIs
- For Native AOT: `PublishAot=true` and a `JsonSerializerContext` that lists your request and response types

---

## Docs

- [Contributing](CONTRIBUTING.md)
- [Architecture](docs/architecture.md)
- [Customization](docs/customization.md)
- [Validation](docs/validation.md)
- [Mapping more than one assembly](docs/assembly-scanning.md)
- [Roadmap](docs/roadmap.md)
- [How to FastSharp](docs/how-to-fastsharp.md)

---

## Minimal APIs and Native AOT

FastSharp registers routes using the same building blocks as **ASP.NET Core Minimal APIs** (`MapGet`, `MapGroup`, route handlers, OpenAPI metadata, etc.). Groups and handlers, policies, filters and fine-grained OpenAPI are all plain Minimal API code.

- [Minimal APIs overview](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis) — Microsoft Learn
- [Native AOT deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/) — Microsoft Learn
- [ASP.NET Core support for Native AOT](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/native-aot) — Microsoft Learn

---

## License

Licensed under the [Apache License, Version 2.0](LICENSE).
