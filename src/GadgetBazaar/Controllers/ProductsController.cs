using System.Security.Claims;
using GadgetBazaar.Data;
using GadgetBazaar.Services;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Module 5: browse, search by name, filter by category, sort by price, details + ratings.</summary>
public class ProductsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ReviewService _reviews;

    public ProductsController(ApplicationDbContext db, ReviewService reviews)
    {
        _db = db;
        _reviews = reviews;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, string sort = "newest")
    {
        var query = _db.Products.Include(p => p.Category).Where(p => p.IsActive).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        query = sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var products = await query.ToListAsync();
        var vm = new ProductListViewModel
        {
            Products = products,
            Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync(),
            Ratings = await RatingHelper.GetRatingsAsync(_db, products.Select(p => p.Id)),
            Search = search,
            CategoryId = categoryId,
            Sort = sort
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products.Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null) return NotFound();

        var reviews = await _db.Reviews
            .Include(r => r.User)
            .Where(r => r.ProductId == id && !r.IsHidden)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var related = await _db.Products.Include(p => p.Category)
            .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != id)
            .Take(4).ToListAsync();

        var vm = new ProductDetailsViewModel
        {
            Product = product,
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating),
            RelatedProducts = related,
            RelatedRatings = await RatingHelper.GetRatingsAsync(_db, related.Select(p => p.Id))
        };

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
        {
            vm.CanReview = await _reviews.CanReviewAsync(userId, id);
            vm.OwnReview = await _reviews.GetOwnReviewAsync(userId, id);
        }
        return View(vm);
    }
}
