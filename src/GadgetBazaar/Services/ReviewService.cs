using GadgetBazaar.Data;
using GadgetBazaar.Models;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Services;

public class ReviewService
{
    private readonly ApplicationDbContext _db;
    public ReviewService(ApplicationDbContext db) => _db = db;

    /// <summary>Only customers whose order was delivered may review the product.</summary>
    public async Task<bool> CanReviewAsync(string userId, int productId)
        => await _db.OrderItems.AnyAsync(i =>
            i.ProductId == productId &&
            i.Order.UserId == userId &&
            i.Order.Status == OrderStatus.Delivered);

    public async Task<Review?> GetOwnReviewAsync(string userId, int productId)
        => await _db.Reviews.FirstOrDefaultAsync(r => r.UserId == userId && r.ProductId == productId);

    /// <summary>Creates the review, or updates it if the customer already reviewed this product.</summary>
    public async Task<string?> UpsertReviewAsync(string userId, int productId, int rating, string? title, string comment)
    {
        if (rating < 1 || rating > 5) return "Rating must be between 1 and 5 stars.";
        if (string.IsNullOrWhiteSpace(comment)) return "Please write a short review.";
        if (!await CanReviewAsync(userId, productId))
            return "You can only review a product after your order for it has been delivered.";

        var review = await GetOwnReviewAsync(userId, productId);
        if (review is null)
        {
            _db.Reviews.Add(new Review
            {
                UserId = userId,
                ProductId = productId,
                Rating = rating,
                Title = title,
                Comment = comment.Trim()
            });
        }
        else
        {
            review.Rating = rating;
            review.Title = title;
            review.Comment = comment.Trim();
            review.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return null;
    }
}
