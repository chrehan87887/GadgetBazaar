namespace GadgetBazaar.Services;

/// <summary>
/// Single source of truth for money rules, used by cart, checkout and tests.
/// Delivery is free for subtotals of Rs 5,000 or more, otherwise Rs 250.
/// </summary>
public static class PricingRules
{
    public const decimal FreeDeliveryThreshold = 5000m;
    public const decimal StandardDeliveryFee = 250m;

    public static decimal DeliveryFee(decimal subtotal)
        => subtotal <= 0m || subtotal >= FreeDeliveryThreshold ? 0m : StandardDeliveryFee;

    public static decimal Total(decimal subtotal) => subtotal + DeliveryFee(subtotal);

    public static string FormatPkr(decimal amount) => $"Rs {amount:N0}";
}
