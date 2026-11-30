# Customization

[Back to README](../README.md)

## Index

- [Architecture](architecture.md)
- [Validation](validation.md)

Everything you customize is plain Minimal API code, at two levels:

- **Group level**, in an endpoint group's `Map`: the route prefix and the conventions shared by every endpoint in the group
- **Endpoint level**, in `IEndpoint.Map`: the route, the handler and per-route metadata

---

# Group level

```csharp
namespace MyApp.Api.Features.Products;

public static class ProductsGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/products")
            .WithTags("Products")
            .WithDescription("Endpoints for managing products")
            .RequireAuthorization()
            .AddEndpointFilter<AuditFilter>();
}
```

Use a **leading slash** in prefixes. A group's conventions apply to its endpoints and to the groups nested inside it, never to sibling groups.

Do not map routes in a group. Routes belong in endpoints.

---

# Endpoint level

```csharp
namespace MyApp.Api.Features.Products.CheckStock;

public sealed class CheckStock : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/{id:int}/stock", Handle)
            .WithName("CheckStock")
            .WithDescription("Returns the stock of one product.");

    private static async Task<Results<Ok<int>, NotFound>> Handle(int id, AppDbContext db, CancellationToken ct) =>
        await db.Products.FindAsync([id], ct) is { } product
            ? TypedResults.Ok(product.Quantity)
            : TypedResults.NotFound();
}
```

With `ProductsGroup` above, the final route is `GET /products/{id}/stock`.

Each `MapGet` / `MapPost` returns a `RouteHandlerBuilder`, so the usual Minimal API extensions apply: `WithName`, `WithDescription`, `Produces`, `RequireAuthorization`, `AddEndpointFilter`, and so on. Endpoint-level settings add to the group's conventions.

Services are **handler parameters**, never constructor parameters: an endpoint has no instance.

---

# DTOs and mapping

FastSharp does not generate DTOs or map them. Write the DTO next to the endpoint (or in the area's `Shared/` namespace when several slices use it) and map it explicitly, for example with a static `From` method:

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

FastSharp does not ship a paging type. Write the one your API needs, for example `public sealed record Page<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems);`, and add each concrete type, such as `Page<ProductDto>`, to your `JsonSerializerContext` when you publish with Native AOT.
