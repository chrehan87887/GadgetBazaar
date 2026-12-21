using System.Security.Claims;
using GadgetBazaar.Services;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GadgetBazaar.Controllers;

/// <summary>Module 6: database-backed cart per user with stock validation.</summary>
[Authorize]
public class CartController : Controller
{
    private readonly CartService _cart;
    public CartController(CartService cart) => _cart = cart;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cart.GetCartAsync(UserId);
        var subtotal = CartService.Subtotal(cart);
        return View(new CartViewModel
        {
            Cart = cart,
            Subtotal = subtotal,
            DeliveryFee = PricingRules.DeliveryFee(subtotal),
            Total = PricingRules.Total(subtotal),
            StockErrors = cart is null || cart.Items.Count == 0
                ? new List<string>()
                : CartService.ValidateStock(cart)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var error = await _cart.AddItemAsync(UserId, productId, quantity);
        if (error is not null) TempData["Error"] = error;
        else TempData["Success"] = "Added to cart.";
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int cartItemId, int quantity)
    {
        var error = await _cart.UpdateQuantityAsync(UserId, cartItemId, quantity);
        if (error is not null) TempData["Error"] = error;
        else TempData["Success"] = "Cart updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        await _cart.RemoveItemAsync(UserId, cartItemId);
        TempData["Success"] = "Item removed from cart.";
        return RedirectToAction(nameof(Index));
    }
}
