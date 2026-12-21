using System.Security.Claims;
using GadgetBazaar.Data;
using GadgetBazaar.Services;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Module 11: verified-purchase reviews (delivered orders only), one per user per product.</summary>
[Authorize]
public class ReviewsController : Controller
{
    private readonly ReviewService _reviews;
    private readonly ApplicationDbContext _db;

    public ReviewsController(ReviewService reviews, ApplicationDbContext db)
    {
        _reviews = reviews;
        _db = db;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please choose a rating and write a short review.";
            return RedirectToAction("Details", "Products", new { id = model.ProductId });
        }
        var error = await _reviews.UpsertReviewAsync(UserId, model.ProductId, model.Rating, model.Title, model.Comment);
        if (error is not null) TempData["Error"] = error;
        else TempData["Success"] = "Thanks! Your review has been saved.";
        return RedirectToAction("Details", "Products", new { id = model.ProductId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id && r.UserId == UserId);
        if (review is null) return NotFound();
        var productId = review.ProductId;
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Your review was deleted.";
        return RedirectToAction("Details", "Products", new { id = productId });
    }
}
