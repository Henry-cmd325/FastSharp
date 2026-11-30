using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FastSharp.Tests.Api.Products;

/// <summary>A nested group: it is mapped inside <see cref="ApiGroup"/> because its namespace is inside ApiGroup's.</summary>
public static class ProductsGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/products").WithTags("Products");
}
