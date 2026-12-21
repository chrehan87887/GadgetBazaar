using GadgetBazaar.Data;
using GadgetBazaar.Models;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Services;

public record CartLine(CartItem Item)
{
    public decimal LineTotal => Item.Product.Price * Item.Quantity;
}

public class CartService
{
    private readonly ApplicationDbContext _db;
    public CartService(ApplicationDbContext db) => _db = db;

    public async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    public async Task<Cart?> GetCartAsync(string userId)
        => await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(c => c.UserId == userId);

    public async Task<int> CountAsync(string userId)
        => await _db.CartItems.Where(i => i.Cart.UserId == userId).SumAsync(i => (int?)i.Quantity) ?? 0;

    public static decimal Subtotal(Cart? cart)
        => cart?.Items.Sum(i => i.Product.Price * i.Quantity) ?? 0m;

    /// <summary>Adds a product, enforcing availability and stock. Returns an error message or null.</summary>
    public async Task<string?> AddItemAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1) return "Quantity must be at least 1.";
        var product = await _db.Products.FindAsync(productId);
        if (product is null || !product.IsActive) return "This product is not available.";
        if (product.StockQuantity <= 0) return $"'{product.Name}' is out of stock.";

        var cart = await GetOrCreateCartAsync(userId);
        var line = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var newQuantity = (line?.Quantity ?? 0) + quantity;
        if (newQuantity > product.StockQuantity)
            return $"Only {product.StockQuantity} unit(s) of '{product.Name}' are in stock.";

        if (line is null)
            cart.Items.Add(new CartItem { ProductId = productId, Quantity = quantity });
        else
            line.Quantity = newQuantity;

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> UpdateQuantityAsync(string userId, int cartItemId, int quantity)
    {
        var item = await _db.CartItems.Include(i => i.Product).Include(i => i.Cart)
            .FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart.UserId == userId);
        if (item is null) return "Cart item not found.";
        if (quantity < 1) return "Quantity must be at least 1. Use Remove to delete the item.";
        if (quantity > item.Product.StockQuantity)
            return $"Only {item.Product.StockQuantity} unit(s) of '{item.Product.Name}' are in stock.";
        item.Quantity = quantity;
        item.Cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task RemoveItemAsync(string userId, int cartItemId)
    {
        var item = await _db.CartItems
            .FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart.UserId == userId);
        if (item is not null)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
        }
    }

    /// <summary>Re-validates every line against live stock right before checkout.</summary>
    public static List<string> ValidateStock(Cart? cart)
    {
        var errors = new List<string>();
        if (cart is null || cart.Items.Count == 0)
        {
            errors.Add("Your cart is empty.");
            return errors;
        }
        foreach (var item in cart.Items)
        {
            if (!item.Product.IsActive)
                errors.Add($"'{item.Product.Name}' is no longer available.");
            else if (item.Quantity > item.Product.StockQuantity)
                errors.Add($"Only {item.Product.StockQuantity} unit(s) of '{item.Product.Name}' are in stock, but your cart has {item.Quantity}.");
        }
        return errors;
    }
}
