using FastSharpApi.Context;
using FastSharpApi.Context.Models;
using FastSharpApi.Features.Products.Shared;
using FastSharp.Modules;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Features.Products.CreateProduct;

public sealed record CreateProductRequest(string Name, double Price, string? Description);

public sealed class CreateProduct : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/", Handle).WithDescription("Creates a product.");

    private static async Task<Results<CreatedAtRoute<ProductDto>, ValidationProblem>> Handle(
        CreateProductRequest request, ApiDbContext db, CancellationToken ct)
    {
        // Simple input checks stay at the API edge, as plain code.
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name)) errors["Name"] = ["Name is required."];
        if (request.Price < 0) errors["Price"] = ["Price cannot be negative."];
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var product = new Product { Name = request.Name, Price = request.Price, Description = request.Description ?? string.Empty };
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        return TypedResults.CreatedAtRoute(ProductDto.From(product), GetProduct.GetProduct.RouteName, new { id = product.Id });
    }
}
