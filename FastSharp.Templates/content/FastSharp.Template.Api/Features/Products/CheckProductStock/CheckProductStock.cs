using FastSharpApi.Context;
using FastSharp.Modules;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Features.Products.CheckProductStock;

public sealed class CheckProductStock : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/{id:int}/stock", Handle).WithDescription("Returns the stock of one product.");

    private static async Task<Results<Ok<int>, NotFound>> Handle(int id, ApiDbContext db, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct);
        return product is null ? TypedResults.NotFound() : TypedResults.Ok(product.Quantity);
    }
}
