# FastSharp

[![NuGet](https://img.shields.io/nuget/v/FastSharp.Modules?logo=nuget)](https://www.nuget.org/packages/FastSharp.Modules)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
[![Publish NuGet packages](https://github.com/Henry-cmd325/FastSharp/actions/workflows/nuget-publish.yml/badge.svg)](https://github.com/Henry-cmd325/FastSharp/actions/workflows/nuget-publish.yml)
[![Stars](https://img.shields.io/github/stars/Henry-cmd325/FastSharp?logo=github&style=flat)](https://github.com/Henry-cmd325/FastSharp)

**FastSharp** is a lightweight library for building APIs in C# and ASP.NET Core (Minimal APIs).

It organizes your application using **Modules (contracts)** and **Endpoints (implementations)**, so you can structure your API by domain instead of technical layers. FastSharp is **Native AOT first**: a source generator finds your modules and endpoints at compile time, so there is no reflection scanning at runtime and apps publish with `PublishAot=true` and no trim warnings.

---

## Why FastSharp?

Minimal APIs are flexible, but as your project grows they often become:

- Repetitive
- Unstructured
- Hard to scale

FastSharp solves this with a simple model:

- **Modules** → define the route group and the conventions shared by its endpoints
- **Endpoints (`IEndpoint`)** → implement behavior as independent classes, one per use case
- **A source generator** → registers every module and endpoint at compile time, safe for trimming and Native AOT

No controllers. No runtime scanning. Just modules organized by domain.

---

## Installation

Create a new FastSharp API with the published template:

```bash
dotnet new install FastSharp.Templates
dotnet new fastsharp-api -n MyApi --Database InMemory --EnableSwagger true
cd MyApi
dotnet run
```

The `fastsharp-api` template scaffolds an EF Core-backed products module with explicit `IEndpoint` implementations and a selectable provider (`InMemory`, `SqlServer`, `Postgres`, or `MySql`).

Or add FastSharp to an existing Minimal API project:

```bash
dotnet add package FastSharp.Modules
```

`FastSharp.Modules` is the core package. It includes the source generator, so you do not add a separate generator reference.

⚠️ FastSharp is currently in **beta**. APIs may change between versions.

---

## Agent Skill

FastSharp includes an agent skill for scaffolding common module work while keeping project conventions visible.

Install it from this repository with the Skills CLI:

```bash
npx skills add Henry-cmd325/FastSharp
```

Use it with:

```text
/fastsharp module
/fastsharp endpoint
```

---

## Quick Start

**1. An endpoint**

```csharp
// Modules/Products/Endpoints/GetProduct.cs
using FastSharp.Modules.Core;

public sealed record ProductDto(int Id, string Name);

public sealed class GetProduct(ProductStore store) : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapGet("/products/{id:int}", (int id) =>
            store.Find(id) is { } product
                ? Results.Ok(new ProductDto(product.Id, product.Name))
                : Results.NotFound());
    }
}
```

Endpoints are created through dependency injection, so they can take services in their constructor.

**2. A module**

```csharp
// Modules/Products/ProductsModule.cs
using FastSharp.Modules.Core;

public sealed class ProductsModule : Module
{
    public ProductsModule()
    {
        // Shared prefix and conventions for every endpoint in the module.
        ConfigureModule("/api", group => group.WithTags("Products"));

        Include<GetProduct>();
    }
}
```

`ConfigureModule` configures the module route group through `IEndpointConventionBuilder`, the shared Minimal API surface for metadata, authorization policies, filters, and other conventions. Each `IEndpoint` maps its concrete routes inside that group, so `/products/{id:int}` above becomes `GET /api/products/{id}`.

**3. Program.cs (Native AOT)**

```csharp
using System.Text.Json.Serialization;
using FastSharp.Modules;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
builder.Services.AddSingleton<ProductStore>();
builder.Services.AddFastSharpEndpoints();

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

`AddFastSharpEndpoints()` also calls `AddProblemDetails()`, so `Results.ValidationProblem(...)` responses serialize under Native AOT without extra setup.

> **Module discovery:** With no arguments, `AddFastSharpEndpoints()` and `MapFastSharpEndpoints()` use the app's **entry assembly** (the project that contains `Program.cs`). If your modules live in a class library, pass that assembly explicitly, for example `AddFastSharpEndpoints(typeof(ProductsModule).Assembly)`. See [Assembly scanning](docs/assembly-scanning.md).

---

## Validation and business rules

FastSharp does not ship a validation framework.

- **Business rules** belong in the domain, as guards in constructors and methods (for example, "stock cannot go below zero"). No caller can skip them.
- **Simple input checks** (a required field, a range) stay at the API edge as plain code in the endpoint, returning `Results.ValidationProblem(...)`.

See [Validation](docs/validation.md).

---

## 🆚 How FastSharp differs from FastEndpoints

FastEndpoints focuses on building endpoints with a structured, opinionated approach.

FastSharp focuses on organizing APIs by domain:

- **Modules (domains) as first-class units**
- **Endpoints (`IEndpoint`) as implementations inside a module**
- **Native AOT first**, with compile-time discovery
- **Closer to Minimal APIs**, with less framework overhead

**When to choose each:**

- Choose **FastEndpoints** if you want a more opinionated endpoint-centric framework with built-in pipeline features.
- Choose **FastSharp** if you prefer explicit modular architecture with lightweight abstractions and domain-oriented organization.

---

## Architecture

FastSharp is built on **Modular Slices**: group your logic by domain, not by technical layers.

```
YourProject/
└── Modules/
    ├── Products/
    │   ├── ProductsModule.cs
    │   ├── Endpoints/
    │   │   ├── GetProduct.cs
    │   │   └── CreateProduct.cs
    │   └── Dtos/
    │       └── ProductDto.cs
    └── Orders/
        ├── OrdersModule.cs
        └── Endpoints/
```

Each module is a self-contained unit: its routes, its DTOs, its endpoints. At compile time, the FastSharp source generator lists every concrete `IFastModule` and `IEndpoint` type in the project. At startup, `AddFastSharpEndpoints` registers them and `MapFastSharpEndpoints` maps them, for the assemblies you pass (default: the entry assembly).

---

## Requirements

- .NET 10 or higher
- ASP.NET Core Minimal APIs
- For Native AOT: `PublishAot=true` and a `JsonSerializerContext` that lists your request and response types

---

## Docs

- [Contributing](CONTRIBUTING.md)
- [Modular architecture](docs/architecture.md)
- [Customization](docs/customization.md)
- [Validation](docs/validation.md)
- [Assembly scanning](docs/assembly-scanning.md)
- [Roadmap](docs/roadmap.md)
- [How to FastSharp](docs/how-to-fastsharp.md)

---

## Minimal APIs and Native AOT

FastSharp registers routes using the same building blocks as **ASP.NET Core Minimal APIs** (`MapGet`, `MapGroup`, route handlers, OpenAPI metadata, etc.). Anything beyond the module structure (handlers, policies, filters, fine-grained OpenAPI) is plain Minimal API code.

- [Minimal APIs overview](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis) — Microsoft Learn
- [Native AOT deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/) — Microsoft Learn
- [ASP.NET Core support for Native AOT](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/native-aot) — Microsoft Learn

---

## License

Licensed under the [Apache License, Version 2.0](LICENSE).
