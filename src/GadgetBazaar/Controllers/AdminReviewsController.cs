using GadgetBazaar.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Module 11 (admin side): moderate reviews - hide/show or delete.</summary>
[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminReviewsController : Controller
{
    private readonly ApplicationDbContext _db;
    public AdminReviewsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index()
        => View(await _db.Reviews.Include(r => r.Product).Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt).ToListAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHidden(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review is null) return NotFound();
        review.IsHidden = !review.IsHidden;
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        TempData["Success"] = review.IsHidden ? "Review hidden from the storefront." : "Review is visible again.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review is null) return NotFound();
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Review deleted.";
        return RedirectToAction(nameof(Index));
    }
}
