using FastSharp.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Api.Products.GetProduct;

/// <summary>A slice one namespace below its group, as in Features/&lt;Area&gt;/&lt;Slice&gt;.</summary>
public sealed class GetProduct : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/{id:int}", (int id) => $"product-{id}");
}
