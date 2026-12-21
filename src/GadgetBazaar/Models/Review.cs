namespace GadgetBazaar.Models;

/// <summary>
/// A product review. Rules enforced in ReviewService + a unique index:
/// only a customer with a delivered order containing the product may review,
/// and each customer gets at most one review per product (editable).
/// </summary>
public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int Rating { get; set; } // 1..5
    public string? Title { get; set; }
    public string Comment { get; set; } = string.Empty;

    /// <summary>Admin moderation: hidden reviews are not shown on the storefront.</summary>
    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
