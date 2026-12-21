using System.Security.Claims;
using GadgetBazaar.Services;
using Microsoft.AspNetCore.Mvc;

namespace GadgetBazaar.ViewComponents;

/// <summary>Shows the live cart item count in the navbar.</summary>
public class CartBadgeViewComponent : ViewComponent
{
    private readonly CartService _cart;
    public CartBadgeViewComponent(CartService cart) => _cart = cart;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var count = userId is null ? 0 : await _cart.CountAsync(userId);
        return View(count);
    }
}
