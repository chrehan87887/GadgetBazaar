using GadgetBazaar.Data;
using GadgetBazaar.Models;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Module 9: admin dashboard with store totals, pending orders and low-stock alerts.</summary>
[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    public AdminController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerRoleId = await _db.Roles
            .Where(r => r.Name == DbSeeder.CustomerRole).Select(r => r.Id).FirstOrDefaultAsync();

        var vm = new AdminDashboardViewModel
        {
            TotalCustomers = await _db.UserRoles.CountAsync(ur => ur.RoleId == customerRoleId),
            TotalProducts = await _db.Products.CountAsync(),
            TotalOrders = await _db.Orders.CountAsync(),
            TotalSales = await _db.Orders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m,
            PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
            LowStockProducts = await _db.Products.CountAsync(p => p.IsActive && p.StockQuantity <= 5),
            RecentOrders = await _db.Orders.Include(o => o.User).Include(o => o.Items)
                .OrderByDescending(o => o.PlacedAt).Take(8).ToListAsync(),
            LowStock = await _db.Products.Include(p => p.Category)
                .Where(p => p.IsActive && p.StockQuantity <= 5)
                .OrderBy(p => p.StockQuantity).Take(8).ToListAsync()
        };
        return View(vm);
    }
}
