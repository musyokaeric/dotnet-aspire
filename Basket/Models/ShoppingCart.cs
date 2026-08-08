namespace Basket.Models;

public class ShoppingCart
{
    public string UserName { get; set; } = default!;
    public List<ShoppingCartItem> Items { get; set; } = new();
    public decimal TotalPrice => Items.Sum(x => x.Price * x.Quantity);
}

public class ShoppingCartItem
{
    // will comes from Catalog module
    public int ProductId { get; set; } = default!;
    public string ProductName { get; set; } = default!;
    public decimal Price { get; set; } = default!;

    public string Color { get; set; } = default!;
    public int Quantity { get; set; } = default!;
}