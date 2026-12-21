using GadgetBazaar.Data;
using GadgetBazaar.Models;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Module 9: manage customers (list, order totals, lock/unlock account).</summary>
[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminCustomersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminCustomersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customers = await _userManager.GetUsersInRoleAsync(DbSeeder.CustomerRole);
        var items = new List<CustomerListItem>();
        foreach (var customer in customers.OrderBy(c => c.FullName))
        {
            var orders = _db.Orders.Where(o => o.UserId == customer.Id && o.Status != OrderStatus.Cancelled);
            items.Add(new CustomerListItem
            {
                User = customer,
                OrderCount = await orders.CountAsync(),
                TotalSpent = await orders.SumAsync(o => (decimal?)o.TotalAmount) ?? 0m,
                IsLockedOut = customer.LockoutEnd.HasValue && customer.LockoutEnd.Value > DateTimeOffset.UtcNow
            });
        }
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        var locked = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
        await _userManager.SetLockoutEnabledAsync(user, true);
        await _userManager.SetLockoutEndDateAsync(user, locked ? null : DateTimeOffset.UtcNow.AddYears(100));
        TempData["Success"] = locked ? $"'{user.FullName}' unlocked." : $"'{user.FullName}' locked and cannot log in.";
        return RedirectToAction(nameof(Index));
    }
}
