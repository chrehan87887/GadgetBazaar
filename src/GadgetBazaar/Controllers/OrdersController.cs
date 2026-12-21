using System.Security.Claims;
using GadgetBazaar.Data;
using GadgetBazaar.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Modules 7 + 12 (customer side): order history, details, status tracking, cancellation.</summary>
[Authorize]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly OrderService _orders;

    public OrdersController(ApplicationDbContext db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await _db.Orders
            .Include(o => o.Items).Include(o => o.Payment)
            .Where(o => o.UserId == UserId)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync();
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order is null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var error = await _orders.CancelByCustomerAsync(id, UserId);
        if (error is not null) TempData["Error"] = error;
        else TempData["Success"] = "Order cancelled and stock restored.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
