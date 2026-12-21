using GadgetBazaar.Data;
using GadgetBazaar.Models;
using GadgetBazaar.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Modules 7/9/10 (admin side): view orders and update status; cancellation restores stock.</summary>
[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminOrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly OrderService _orders;

    public AdminOrdersController(ApplicationDbContext db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    [HttpGet]
    public async Task<IActionResult> Index(OrderStatus? status, string? search)
    {
        var query = _db.Orders.Include(o => o.User).Include(o => o.Items).Include(o => o.Payment).AsQueryable();
        if (status.HasValue) query = query.Where(o => o.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(o => o.OrderNumber.Contains(search) || o.ShippingName.Contains(search));
        ViewBag.Status = status;
        ViewBag.Search = search;
        return View(await query.OrderByDescending(o => o.PlacedAt).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .Include(o => o.User)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var error = await _orders.UpdateStatusAsync(id, status);
        if (error is not null) TempData["Error"] = error;
        else TempData["Success"] = $"Order status updated to {status}.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
