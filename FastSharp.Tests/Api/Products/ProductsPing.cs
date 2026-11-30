using FastSharp.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Api.Products;

/// <summary>An endpoint in the same namespace as its group.</summary>
public sealed class ProductsPing : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) => app.MapGet("/ping", () => "pong-products");
}
