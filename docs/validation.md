# Validation

[Back to README](../README.md)

## Index

- [Customization](customization.md)
- [Architecture](architecture.md)

FastSharp does not ship a validation framework. Rules go in one of two places, depending on what they protect.

## Business rules: in the domain

A business rule, such as "stock cannot go below zero", belongs in the domain class, as a guard in its constructor or methods. Then no caller can skip it: not an endpoint, not a background job, not a test.

```csharp
public class Product
{
    public int Quantity { get; private set; }

    public void AddQuantity(int quantity)
    {
        if (Quantity + quantity < 0)
        {
            throw new InvalidOperationException($"Stock cannot go below zero. Current stock: {Quantity}.");
        }

        Quantity += quantity;
    }
}
```

## Input checks: at the API edge

Simple checks on the request shape (a required field, a range, a maximum length) stay in the endpoint as plain code. Return `Results.ValidationProblem(...)` so clients get a standard `400 Bad Request` with an `errors` object.

```csharp
public sealed class UpdateProductsStock(ApiDbContext db) : IEndpoint
{
    public record UpdateProductStock(int Quantity);

    public void Map(RouteGroupBuilder app)
    {
        app.MapPost("/products/{id:int}/stock", async (int id, UpdateProductStock request) =>
        {
            if (request.Quantity == 0)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["Quantity"] = ["Quantity cannot be 0."]
                });
            }

            var product = await db.Products.FindAsync(id);
            if (product is null) return Results.NotFound();

            try
            {
                product.AddQuantity(request.Quantity); // the domain guard
            }
            catch (InvalidOperationException ex)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["Quantity"] = [ex.Message] });
            }

            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
```

The response for an invalid request:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Quantity": ["Quantity cannot be 0."]
  }
}
```

## Native AOT

`AddFastSharpEndpoints()` calls `AddProblemDetails()`. That registers the framework's JSON metadata for `ProblemDetails`, so `ValidationProblem` responses serialize under Native AOT even when your `JsonSerializerContext` does not list them.

## Why FastSharp no longer integrates FluentValidation

Earlier versions offered `WithValidation<T>()` with FluentValidation and registered validators by scanning assemblies. Under Native AOT, trimming removed the validators from that scan, so `WithValidation<T>()` silently did nothing and invalid requests returned `200 OK`. Plain code and domain guards have no such failure mode.

## Example in this repository

- `Samples/QuickStart/Context/Models/Product.cs` (domain guard)
- `Samples/QuickStart/Modules/Products/Endpoints/CreateProduct.cs` and `UpdateProductsStock.cs` (input checks)
