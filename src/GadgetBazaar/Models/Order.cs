namespace GadgetBazaar.Models;

public class Order
{
    public int Id { get; set; }

    /// <summary>Human-friendly unique order number, e.g. GB-20261214-8F3K2A.</summary>
    public string OrderNumber { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    /// <summary>Optional link to the saved address that was selected at checkout.</summary>
    public int? AddressId { get; set; }
    public Address? Address { get; set; }

    // Shipping snapshot: copied at checkout so later address edits/deletes
    // never change the record of where this order was delivered.
    public string ShippingName { get; set; } = string.Empty;
    public string ShippingPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string ShippingCity { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal TotalAmount { get; set; }

    /// <summary>Guards inventory restore so cancelling twice cannot add stock twice.</summary>
    public bool StockRestored { get; set; }

    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
}
