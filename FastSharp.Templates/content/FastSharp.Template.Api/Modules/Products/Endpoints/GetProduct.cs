using FastSharpApi.Context;
using FastSharpApi.Modules.Products.Dtos;
using FastSharp.Modules.Core;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Modules.Products.Endpoints;

public class GetProduct : IEndpoint
{
    public void Map(RouteGroupBuilder app)
    {
        app.MapGet("/products/{id:int}", async Task<Results<Ok<ProductDto>, NotFound>> (int id, ApiDbContext db, CancellationToken ct) =>
        {
            var product = await db.Products.FindAsync([id], ct);
            return product is null ? TypedResults.NotFound() : TypedResults.Ok(ProductDto.From(product));
        })
        .WithName(nameof(GetProduct))
        .WithDescription("Gets one product by id.");
    }
}
