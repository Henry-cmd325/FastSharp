using FastSharpApi.Context.Models;

namespace FastSharpApi.Features.Products.Shared;

public record ProductDto(int Id, string Name, double Price, string Description, int Quantity)
{
    public static ProductDto From(Product product) =>
        new(product.Id, product.Name, product.Price, product.Description, product.Quantity);
}
