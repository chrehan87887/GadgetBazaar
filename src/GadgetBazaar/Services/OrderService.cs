using GadgetBazaar.Data;
using GadgetBazaar.Models;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Services;

/// <summary>
/// Order placement and lifecycle. Placement runs inside one database
/// transaction: validate stock -> create order/items/payment -> decrement
/// stock -> clear cart. Either everything succeeds or nothing is saved.
/// </summary>
public class OrderService
{
    private readonly ApplicationDbContext _db;
    private readonly CartService _cart;
    public OrderService(ApplicationDbContext db, CartService cart)
    {
        _db = db;
        _cart = cart;
    }

    public static string GenerateOrderNumber(DateTime utcNow)
    {
        // e.g. GB-20261214-8F3K2A ; uniqueness is also enforced by a DB unique index.
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        return $"GB-{utcNow:yyyyMMdd}-{suffix}";
    }

    public async Task<(Order? Order, List<string> Errors)> PlaceOrderAsync(string userId, int addressId)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId);
        if (address is null) return (null, new List<string> { "Please select a valid delivery address." });

        var cart = await _cart.GetCartAsync(userId);
        var errors = CartService.ValidateStock(cart);
        if (errors.Count > 0 || cart is null) return (null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync();

        // Re-check stock with fresh product rows inside the transaction so two
        // simultaneous checkouts cannot both take the last unit.
        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        foreach (var item in cart.Items)
        {
            var product = products[item.ProductId];
            if (!product.IsActive || item.Quantity > product.StockQuantity)
                return (null, new List<string> { $"Not enough stock for '{product.Name}'." });
        }

        var subtotal = cart.Items.Sum(i => products[i.ProductId].Price * i.Quantity);
        var deliveryFee = PricingRules.DeliveryFee(subtotal);

        string orderNumber;
        do { orderNumber = GenerateOrderNumber(DateTime.UtcNow); }
        while (await _db.Orders.AnyAsync(o => o.OrderNumber == orderNumber));

        var order = new Order
        {
            OrderNumber = orderNumber,
            UserId = userId,
            AddressId = address.Id,
            ShippingName = address.FullName,
            ShippingPhone = address.Phone,
            ShippingAddress = address.StreetAddress,
            ShippingCity = address.City,
            Status = OrderStatus.Pending,
            Subtotal = subtotal,
            DeliveryFee = deliveryFee,
            TotalAmount = subtotal + deliveryFee,
            PlacedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        foreach (var item in cart.Items)
        {
            var product = products[item.ProductId];
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = item.Quantity,
                LineTotal = product.Price * item.Quantity
            });
            product.StockQuantity -= item.Quantity; // inventory decrement
        }

        order.Payment = new Payment
        {
            Method = PaymentMethod.CashOnDelivery,
            Status = PaymentStatus.Pending, // collected in cash when delivered
            Amount = order.TotalAmount
        };

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cart.Items);
        cart.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return (order, new List<string>());
    }

    /// <summary>
    /// Admin status change. Delivered marks the COD payment as Paid.
    /// Cancelled restores stock exactly once (guarded by Order.StockRestored).
    /// </summary>
    public async Task<string?> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _db.Orders
            .Include(o => o.Items).Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return "Order not found.";
        if (order.Status == OrderStatus.Delivered && newStatus != OrderStatus.Delivered)
            return "A delivered order cannot change status.";
        if (order.Status == OrderStatus.Cancelled && newStatus != OrderStatus.Cancelled)
            return "A cancelled order cannot be reopened.";

        if (newStatus == OrderStatus.Cancelled)
            await RestoreStockAsync(order);

        order.Status = newStatus;
        order.UpdatedAt = DateTime.UtcNow;

        if (order.Payment is not null)
        {
            if (newStatus == OrderStatus.Delivered)
            {
                order.Payment.Status = PaymentStatus.Paid;
                order.Payment.PaidAt = DateTime.UtcNow;
            }
            else if (newStatus == OrderStatus.Cancelled)
            {
                order.Payment.Status = order.Payment.Status == PaymentStatus.Paid
                    ? PaymentStatus.Refunded
                    : PaymentStatus.Cancelled;
            }
        }

        await _db.SaveChangesAsync();
        return null;
    }

    /// <summary>Customer self-cancellation, allowed only before shipping.</summary>
    public async Task<string?> CancelByCustomerAsync(int orderId, string userId)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null) return "Order not found.";
        if (order.Status is OrderStatus.Shipped or OrderStatus.Delivered)
            return "This order has already been shipped and cannot be cancelled online.";
        if (order.Status == OrderStatus.Cancelled) return "This order is already cancelled.";
        return await UpdateStatusAsync(orderId, OrderStatus.Cancelled);
    }

    private async Task RestoreStockAsync(Order order)
    {
        if (order.StockRestored) return; // restore once only
        foreach (var item in order.Items)
        {
            var product = await _db.Products.FindAsync(item.ProductId);
            if (product is not null) product.StockQuantity += item.Quantity;
        }
        order.StockRestored = true;
    }
}
