using FastSharpApi.Context;
using FastSharpApi.Features.Products.Shared;
using FastSharp.Modules;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FastSharpApi.Features.Products.ListProducts;

public sealed class ListProducts : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/", Handle).WithDescription("Lists all products.");

    private static async Task<Ok<List<ProductDto>>> Handle(ApiDbContext db, CancellationToken ct)
    {
        var products = await db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);
        return TypedResults.Ok(products.Select(ProductDto.From).ToList());
    }
}
