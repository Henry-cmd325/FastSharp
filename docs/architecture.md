# Architecture

[Back to README](../README.md)

## Index

- [Design philosophy](#design-philosophy)
- [Endpoints](#endpoints)
- [Endpoint groups](#endpoint-groups)
- [How an endpoint finds its group](#how-an-endpoint-finds-its-group)
- [Relationship with Vertical Slice Architecture](#relationship-with-vertical-slice-architecture)
- [Build-time checks](#build-time-checks)
- [Native AOT](#native-aot)

---

## Design philosophy

FastSharp organizes a Minimal API by **namespace**: the namespace tree of your code is the route tree of your API. You write two kinds of code, and FastSharp maps them at compile time:

- **Endpoints** (`IEndpoint`): one use case each, with a static `Map` method
- **Endpoint groups**: plain `MapGroup` calls that set a route prefix and shared conventions for an area

There are no module classes, no registration lists and no runtime scanning. Everything else is plain Minimal API code.

> 🧠 For a practical project layout, see [How to FastSharp](how-to-fastsharp.md).

---

## Endpoints

```csharp
namespace MyApp.Api.Features.Products.CreateProduct;

public sealed class CreateProduct : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/", Handle).WithDescription("Creates a product.");

    private static async Task<Results<Created<ProductDto>, ValidationProblem>> Handle(
        CreateProductRequest request, AppDbContext db, CancellationToken ct)
    {
        // plain input checks, then the domain call
    }
}
```

`Map` is `static`, so an endpoint has no instance and no constructor. Its dependencies are **handler parameters**, which ASP.NET Core resolves for each request with the right lifetime. This rules out a classic bug: a scoped service such as a `DbContext` captured once at startup and reused, already disposed, by every request.

---

## Endpoint groups

An endpoint group is a static class with exactly this method:

```csharp
namespace MyApp.Api.Features.Products;

public static class ProductsGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/products")
            .WithTags("Products")
            .RequireAuthorization();
}
```

The body is plain Minimal API code: anything you can chain on `MapGroup` (metadata, authorization, filters, OpenAPI) applies to every endpoint in the group. FastSharp finds the group by the shape of its `Map` method; it needs no attribute and no interface.

---

## How an endpoint finds its group

1. **Closest group wins.** An endpoint is mapped inside the group in its own namespace or, if there is none, in the closest enclosing namespace.
2. **Groups nest by namespace.** A group is mapped inside the closest group in an enclosing namespace.
3. **No group above means the root.** The endpoint is mapped on the application itself (useful for `/health`).
4. **One group per namespace.**
5. **The namespace decides, not the folder.** Moving a file without changing its namespace changes nothing.

```
MyApp.Api/Features/
  FeaturesGroup.cs        // MyApp.Api.Features             "/api" + shared auth
  Products/
    ProductsGroup.cs      // MyApp.Api.Features.Products    "/products" inside "/api"
    CreateProduct/        // ...Products.CreateProduct      POST /api/products
    GetProduct/           // ...Products.GetProduct         GET  /api/products/{id}
    Shared/               // DTOs shared by the slices; no endpoints, no group
```

```mermaid
graph TD
    App[app] --> F["FeaturesGroup  /api"]
    F --> P["ProductsGroup  /products"]
    P --> C["CreateProduct  POST /"]
    P --> G["GetProduct  GET /{id}"]
    App --> H["Health  GET /health"]
```

---

## Relationship with Vertical Slice Architecture

Each endpoint is one slice: one use case with its request, its handler and its response, in its own namespace. The group of an area (`Features/<Area>/<Area>Group.cs`) holds the conventions its slices share, and `Shared/` holds what several slices of the area use.

---

## Build-time checks

The source generator reports mistakes as build diagnostics, so they cannot drift in silently:

| Id | Severity | Rule |
| --- | --- | --- |
| FS001 | Error | More than one endpoint group in the same namespace |
| FS002 | Warning | A static class looks like a group (its name ends in `Group`, or it has a `Map(IEndpointRouteBuilder ...)` method) but does not have the exact group signature, so FastSharp ignores it |
| FS003 | Error | Two endpoints map the same HTTP method and route. Checked when the group prefixes and route patterns are constant strings; route parameters count as equal (`{id:int}` and `{productId}`) |
| FS004 | Error | A class implements `IEndpoint` but cannot be mapped: it is abstract, generic, or not visible to the rest of its assembly |

---

## Native AOT

FastSharp is designed for Native AOT:

- The source generator writes every `Map` call at compile time; there is no reflection scanning and nothing is registered in or resolved from dependency injection.
- `FastSharp.Modules` is built with `IsAotCompatible=true` and fails on any trim or AOT warning.
- CI publishes a sample app with `PublishAot=true`, runs the binary, and calls its endpoints, including endpoints from a second assembly (`eng/aot-smoke.sh`).

Your app still needs a `JsonSerializerContext` that lists its request and response types, because Native AOT has no reflection-based JSON.
