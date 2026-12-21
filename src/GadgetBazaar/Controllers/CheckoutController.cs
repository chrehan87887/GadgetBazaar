using System.Security.Claims;
using GadgetBazaar.Data;
using GadgetBazaar.Models;
using GadgetBazaar.Services;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>
/// Module 8: checkout with address selection (or add new), order summary,
/// delivery-fee rule and Cash on Delivery. No card data is collected.
/// </summary>
[Authorize]
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly CartService _cart;
    private readonly OrderService _orders;

    public CheckoutController(ApplicationDbContext db, CartService cart, OrderService orders)
    {
        _db = db;
        _cart = cart;
        _orders = orders;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cart.GetCartAsync(UserId);
        if (cart is null || cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }
        var stockErrors = CartService.ValidateStock(cart);
        if (stockErrors.Count > 0)
        {
            TempData["Error"] = string.Join(" ", stockErrors);
            return RedirectToAction("Index", "Cart");
        }
        return View(await BuildViewModelAsync(cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        var cart = await _cart.GetCartAsync(UserId);
        if (cart is null || cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        int addressId;
        if (model.UseNewAddress)
        {
            // Validate only the nested new-address fields.
            ModelState.Clear();
            if (!TryValidateModel(model.NewAddress, nameof(model.NewAddress)))
            {
                var vm = await BuildViewModelAsync(cart);
                vm.UseNewAddress = true;
                vm.NewAddress = model.NewAddress;
                return View("Index", vm);
            }
            var address = new Address
            {
                UserId = UserId,
                FullName = model.NewAddress.FullName,
                Phone = model.NewAddress.Phone,
                StreetAddress = model.NewAddress.StreetAddress,
                City = model.NewAddress.City,
                Province = model.NewAddress.Province,
                PostalCode = model.NewAddress.PostalCode,
                IsDefault = !await _db.Addresses.AnyAsync(a => a.UserId == UserId)
            };
            _db.Addresses.Add(address);
            await _db.SaveChangesAsync();
            addressId = address.Id;
        }
        else
        {
            if (model.SelectedAddressId is null)
            {
                ModelState.AddModelError(nameof(model.SelectedAddressId), "Please select a delivery address or add a new one.");
                return View("Index", await BuildViewModelAsync(cart));
            }
            addressId = model.SelectedAddressId.Value;
        }

        var (order, errors) = await _orders.PlaceOrderAsync(UserId, addressId);
        if (order is null)
        {
            TempData["Error"] = string.Join(" ", errors);
            return RedirectToAction("Index", "Cart");
        }

        TempData["Success"] = $"Order {order.OrderNumber} placed successfully. Please keep {PricingRules.FormatPkr(order.TotalAmount)} ready for Cash on Delivery.";
        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }

    private async Task<CheckoutViewModel> BuildViewModelAsync(Cart cart)
    {
        var addresses = await _db.Addresses
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault)
            .ToListAsync();
        var subtotal = CartService.Subtotal(cart);
        return new CheckoutViewModel
        {
            Cart = cart,
            Addresses = addresses,
            Subtotal = subtotal,
            DeliveryFee = PricingRules.DeliveryFee(subtotal),
            Total = PricingRules.Total(subtotal),
            SelectedAddressId = addresses.FirstOrDefault(a => a.IsDefault)?.Id ?? addresses.FirstOrDefault()?.Id,
            UseNewAddress = addresses.Count == 0
        };
    }
}
