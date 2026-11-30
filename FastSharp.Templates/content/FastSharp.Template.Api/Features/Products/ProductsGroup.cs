namespace FastSharpApi.Features.Products;

/// <summary>
/// The products area. Every endpoint in this namespace, or in a namespace below it, is mapped
/// inside this group, so it shares the "/api/products" prefix and these conventions.
/// </summary>
public static class ProductsGroup
{
    public static RouteGroupBuilder Map(IEndpointRouteBuilder parent) =>
        parent.MapGroup("/api/products")
            .WithTags("Products")
            .WithDescription("Endpoints of the products area");
}
