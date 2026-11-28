using FastSharpApi.Modules.Products.Endpoints;
using FastSharp.Modules.Core;

namespace FastSharpApi.Modules.Products;

public class ProductsModule : Module
{
    public ProductsModule()
    {
        // Every endpoint below shares the "/api" prefix and these conventions.
        ConfigureModule("/api", group => group
            .WithTags("Products")
            .WithDescription("Endpoints of the products module"));

        Include<ListProducts>();
        Include<GetProduct>();
        Include<CreateProduct>();
        Include<CheckProductStock>();
        Include<UpdateProductsStock>();
    }
}
