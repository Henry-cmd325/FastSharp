using FastSharpApi.Context;
using FastSharp.Modules.Core;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Modules.Products.Endpoints;

public class UpdateProductsStock : IEndpoint
{
    public record UpdateProductStock(int Quantity);

    public void Map(RouteGroupBuilder app)
    {
        app.MapPost("/products/{id:int}/stock", async Task<Results<NoContent, NotFound, ValidationProblem>> (int id, UpdateProductStock request, ApiDbContext db, CancellationToken ct) =>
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
        })
        .WithDescription("Adds stock to a product, or removes it with a negative quantity.");
    }
}
