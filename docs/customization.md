# Customization

[Back to README](../README.md)

## Index

- [Modular architecture](architecture.md)
- [Validation](validation.md)

FastSharp can be customized at two levels:

- **Module level** with `ConfigureModule(...)`: the route prefix and conventions shared by every endpoint in the module
- **Endpoint level** in `IEndpoint.Map(...)`: plain Minimal API code for each route

---

# Module level

`ConfigureModule` sets the module's route prefix (use a **leading slash**, e.g. `"/api"`) and receives `IEndpointConventionBuilder`, the common Minimal API convention builder surface for metadata, authorization policies, filters, and similar group-level conventions.

```csharp
using FastSharp.Modules.Core;

public class ProductsModule : Module
{
    public ProductsModule()
    {
        ConfigureModule("/api", module => module
            .WithTags("Products")
            .WithDescription("Endpoints for managing products in the inventory")
            .RequireAuthorization());

        Include<ListProducts>();
        Include<CheckStock>();
    }
}
```

The default module prefix is `/api` when you do not call `ConfigureModule(...)`.

Do not use `ConfigureModule` to map routes. Routes belong in `IEndpoint.Map(RouteGroupBuilder app)`, where FastSharp passes the module route group.

---

# Endpoint level

## 1) Define the endpoint

```csharp
// YourProject/Modules/Products/Endpoints/CheckStock.cs
using FastSharp.Modules.Core;

public class CheckStock(ProductStore store) : IEndpoint
{
    public void Map(RouteGroupBuilder group)
    {
        group.MapGet("/products/{id:int}/stock", (int id) =>
            store.Find(id) is { } product ? Results.Ok(product.Quantity) : Results.NotFound())
        .WithDescription("Returns the stock of one product.");
    }
}
```

Endpoints are created through dependency injection when the module is mapped, so they can take services in their constructor. Services needed per request (such as a `DbContext`) should be handler parameters instead, so each request gets its own instance.

## 2) Include it in the module

Register each endpoint explicitly with `Include<T>()`.

```csharp
public class ProductsModule : Module
{
    public ProductsModule()
    {
        ConfigureModule("/api", module => module.WithTags("Products"));
        Include<CheckStock>();
    }
}
```

If the endpoint maps `group.MapGet("/products/{id:int}/stock", ...)` and the module prefix is `ConfigureModule("/api", ...)`, the final route is `GET /api/products/{id}/stock`.

## 3) Per-endpoint metadata

Each `MapGet` / `MapPost` returns a `RouteHandlerBuilder`, so the usual Minimal API extensions apply: `WithName`, `WithDescription`, `Produces`, `RequireAuthorization`, `AddEndpointFilter`, and so on. Endpoint-level settings add to the conventions from `ConfigureModule`.

---

# DTOs and mapping

FastSharp does not generate DTOs or map them. Write the DTO next to the endpoint and map it explicitly, for example with a static `From` method:

```csharp
public record ProductDto(int Id, string Name, double Price)
{
    public static ProductDto From(Product product) => new(product.Id, product.Name, product.Price);
}
```

Explicit mapping is plain code: it is easy to review, and it works with trimming and Native AOT.

For Native AOT, add every request and response type to your app's `JsonSerializerContext`.

---

# Pagination

`FastSharp.Models` provides `PagedResult<T>` for list endpoints that page their results. Add the concrete type, such as `PagedResult<ProductDto>`, to your `JsonSerializerContext` when you publish with Native AOT.
