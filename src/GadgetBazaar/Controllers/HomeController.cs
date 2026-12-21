using System.Diagnostics;
using GadgetBazaar.Data;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    public HomeController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var products = await _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var vm = new HomeViewModel
        {
            Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync(),
            FeaturedProducts = products.Where(p => p.CompareAtPrice.HasValue).Take(4).ToList(),
            LatestProducts = products.Take(8).ToList(),
            Ratings = await RatingHelper.GetRatingsAsync(_db, products.Select(p => p.Id))
        };
        return View(vm);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

/// <summary>Shared helper: average rating + review count per product (visible reviews only).</summary>
public static class RatingHelper
{
    public static async Task<Dictionary<int, (double Average, int Count)>> GetRatingsAsync(
        ApplicationDbContext db, IEnumerable<int> productIds)
    {
        var ids = productIds.ToList();
        var rows = await db.Reviews
            .Where(r => ids.Contains(r.ProductId) && !r.IsHidden)
            .GroupBy(r => r.ProductId)
            .Select(g => new { ProductId = g.Key, Average = g.Average(r => r.Rating), Count = g.Count() })
            .ToListAsync();
        return rows.ToDictionary(r => r.ProductId, r => (r.Average, r.Count));
    }
}
