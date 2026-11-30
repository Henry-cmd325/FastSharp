using FastSharpApi.Context;
using FastSharp.Modules;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Features.Products.UpdateProductStock;

public sealed record UpdateProductStockRequest(int Quantity);

public sealed class UpdateProductStock : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/{id:int}/stock", Handle)
            .WithDescription("Adds stock to a product, or removes it with a negative quantity.");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> Handle(
        int id, UpdateProductStockRequest request, ApiDbContext db, CancellationToken ct)
    {
        if (request.Quantity == 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Quantity"] = ["Quantity cannot be 0."] });
        }

        var product = await db.Products.FindAsync([id], ct);
        if (product is null) return TypedResults.NotFound();

        try
        {
            // The domain enforces the business rule (stock cannot go below zero).
            product.AddQuantity(request.Quantity);
        }
        catch (InvalidOperationException ex)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Quantity"] = [ex.Message] });
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
