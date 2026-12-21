using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace GadgetBazaar.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Unique stock-keeping unit, e.g. GB-CHG-001.</summary>
    [Required, StringLength(40), Display(Name = "SKU")]
    public string Sku { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Current selling price in PKR.</summary>
    [Range(typeof(decimal), "1", "10000000", ErrorMessage = "Price must be greater than zero.")]
    [Display(Name = "Price (Rs)")]
    public decimal Price { get; set; }

    /// <summary>Optional old price shown struck-through when a discount applies.</summary>
    [Range(typeof(decimal), "1", "10000000", ErrorMessage = "Compare-at price must be greater than zero.")]
    [Display(Name = "Old price (Rs, optional)")]
    public decimal? CompareAtPrice { get; set; }

    [Range(0, 100000, ErrorMessage = "Stock cannot be negative.")]
    [Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }

    /// <summary>Inactive products are hidden from the storefront (soft delete).</summary>
    [Display(Name = "Active (visible in store)")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required, Display(Name = "Category")]
    public int CategoryId { get; set; }

    // Navigation property: not posted by the scaffolded admin form
    // (only CategoryId is), so MVC must not require it during validation.
    [ValidateNever]
    public Category Category { get; set; } = null!;

    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    [NotMapped]
    public bool IsInStock => IsActive && StockQuantity > 0;

    [NotMapped]
    public string AvailabilityText => !IsActive ? "Unavailable"
        : StockQuantity <= 0 ? "Out of stock"
        : StockQuantity <= 5 ? $"Only {StockQuantity} left"
        : "In stock";
}
