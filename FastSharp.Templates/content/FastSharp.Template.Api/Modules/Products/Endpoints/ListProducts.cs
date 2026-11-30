using FastSharpApi.Context;
using FastSharpApi.Modules.Products.Dtos;
using FastSharp.Modules.Core;
using Microsoft.EntityFrameworkCore;

namespace FastSharpApi.Modules.Products.Endpoints;

public class ListProducts : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapGet("/products", async (ApiDbContext db, CancellationToken ct) =>
        {
            var products = await db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);
            return TypedResults.Ok(products.Select(ProductDto.From).ToList());
        })
        .WithDescription("Lists all products.");
    }
}
