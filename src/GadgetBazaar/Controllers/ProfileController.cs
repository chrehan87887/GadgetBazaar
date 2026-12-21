using System.Security.Claims;
using GadgetBazaar.Data;
using GadgetBazaar.Models;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>Module 2: profile view/update, contact details, change password, delivery addresses CRUD.</summary>
[Authorize]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == UserId);
        var vm = new ProfileViewModel
        {
            Email = user?.Email ?? string.Empty,
            FullName = profile?.FullName ?? user?.FullName ?? string.Empty,
            PhoneNumber = profile?.PhoneNumber ?? user?.PhoneNumber,
            City = profile?.City,
            DateOfBirth = profile?.DateOfBirth
        };
        ViewBag.Addresses = await _db.Addresses
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.City)
            .ToListAsync();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        model.Email = user?.Email ?? string.Empty;
        if (!ModelState.IsValid)
        {
            ViewBag.Addresses = await _db.Addresses.Where(a => a.UserId == UserId).ToListAsync();
            return View(model);
        }

        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == UserId);
        if (profile is null)
        {
            profile = new CustomerProfile { UserId = UserId };
            _db.CustomerProfiles.Add(profile);
        }
        profile.FullName = model.FullName;
        profile.PhoneNumber = model.PhoneNumber;
        profile.City = model.City;
        profile.DateOfBirth = model.DateOfBirth;
        profile.UpdatedAt = DateTime.UtcNow;

        if (user is not null)
        {
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            await _userManager.UpdateAsync(user);
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction("Login", "Account");
        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }
        TempData["Success"] = "Password changed successfully.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Delivery addresses -------------------------------------------------
    [HttpGet]
    public IActionResult AddAddress() => View("AddressForm", new AddressViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAddress(AddressViewModel model)
    {
        if (!ModelState.IsValid) return View("AddressForm", model);
        var address = new Address
        {
            UserId = UserId, FullName = model.FullName, Phone = model.Phone,
            StreetAddress = model.StreetAddress, City = model.City,
            Province = model.Province, PostalCode = model.PostalCode, IsDefault = model.IsDefault
        };
        if (address.IsDefault) await ClearDefaultAsync();
        if (!await _db.Addresses.AnyAsync(a => a.UserId == UserId)) address.IsDefault = true;
        _db.Addresses.Add(address);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Address added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> EditAddress(int id)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == UserId);
        if (address is null) return NotFound();
        return View("AddressForm", new AddressViewModel
        {
            Id = address.Id, FullName = address.FullName, Phone = address.Phone,
            StreetAddress = address.StreetAddress, City = address.City,
            Province = address.Province, PostalCode = address.PostalCode, IsDefault = address.IsDefault
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAddress(AddressViewModel model)
    {
        if (!ModelState.IsValid) return View("AddressForm", model);
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == model.Id && a.UserId == UserId);
        if (address is null) return NotFound();
        address.FullName = model.FullName;
        address.Phone = model.Phone;
        address.StreetAddress = model.StreetAddress;
        address.City = model.City;
        address.Province = model.Province;
        address.PostalCode = model.PostalCode;
        if (model.IsDefault && !address.IsDefault) await ClearDefaultAsync();
        address.IsDefault = model.IsDefault;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Address updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == UserId);
        if (address is not null)
        {
            _db.Addresses.Remove(address);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Address deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task ClearDefaultAsync()
    {
        var defaults = await _db.Addresses.Where(a => a.UserId == UserId && a.IsDefault).ToListAsync();
        foreach (var d in defaults) d.IsDefault = false;
    }
}
