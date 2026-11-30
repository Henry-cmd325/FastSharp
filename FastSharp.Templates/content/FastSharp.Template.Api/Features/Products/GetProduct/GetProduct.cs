using FastSharpApi.Context;
using FastSharpApi.Features.Products.Shared;
using FastSharp.Modules;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FastSharpApi.Features.Products.GetProduct;

public sealed class GetProduct : IEndpoint
{
    /// <summary>The route name, used by endpoints that link to a product.</summary>
    public const string RouteName = "GetProduct";

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/{id:int}", Handle)
            .WithName(RouteName)
            .WithDescription("Gets one product by id.");

    private static async Task<Results<Ok<ProductDto>, NotFound>> Handle(int id, ApiDbContext db, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct);
        return product is null ? TypedResults.NotFound() : TypedResults.Ok(ProductDto.From(product));
    }
}
