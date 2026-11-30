using FastSharpApi.Context;
using FastSharp.Modules.Core;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Modules.Products.Endpoints;

public class CheckProductStock : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapGet("/products/{id:int}/stock", async Task<Results<Ok<int>, NotFound>> (int id, ApiDbContext db, CancellationToken ct) =>
        {
            var product = await db.Products.FindAsync([id], ct);
            return product is null ? TypedResults.NotFound() : TypedResults.Ok(product.Quantity);
        })
        .WithDescription("Returns the stock of one product.");
    }
}
