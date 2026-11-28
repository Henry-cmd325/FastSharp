using FastSharpApi.Context;
using FastSharpApi.Context.Models;
using FastSharpApi.Modules.Products.Dtos;
using FastSharp.Modules.Core;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Modules.Products.Endpoints;

public class CreateProduct : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapPost("/products", async Task<Results<CreatedAtRoute<ProductDto>, ValidationProblem>> (ProductRequest request, ApiDbContext db, CancellationToken ct) =>
        {
            // Simple input checks stay at the API edge, as plain code.
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Name)) errors["Name"] = ["Name is required."];
            if (request.Price < 0) errors["Price"] = ["Price cannot be negative."];
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

            var product = new Product { Name = request.Name, Price = request.Price, Description = request.Description ?? string.Empty };
            db.Products.Add(product);
            await db.SaveChangesAsync(ct);

            return TypedResults.CreatedAtRoute(ProductDto.From(product), nameof(GetProduct), new { id = product.Id });
        })
        .WithDescription("Creates a product.");
    }
}
