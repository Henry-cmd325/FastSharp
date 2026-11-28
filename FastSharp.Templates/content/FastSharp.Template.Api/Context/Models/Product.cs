namespace FastSharpApi.Context.Models;

public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public double Price { get; set; }

    public string Description { get; set; } = null!;

    public int Quantity { get; private set; }

    /// <summary>Adds or removes stock. Business rules live in the domain, so no caller can skip them.</summary>
    /// <exception cref="InvalidOperationException">The change would leave the stock below zero.</exception>
    public void AddQuantity(int quantity)
    {
        if (Quantity + quantity < 0)
        {
            throw new InvalidOperationException($"Stock cannot go below zero. Current stock: {Quantity}.");
        }

        Quantity += quantity;
    }
}
