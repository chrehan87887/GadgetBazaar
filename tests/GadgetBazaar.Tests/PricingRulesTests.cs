using GadgetBazaar.Services;
using Xunit;

namespace GadgetBazaar.Tests;

public class PricingRulesTests
{
    [Theory]
    [InlineData(0, 0)]        // empty cart: no delivery fee
    [InlineData(599, 250)]    // below threshold: standard fee
    [InlineData(4999, 250)]   // just below free-delivery threshold
    [InlineData(5000, 0)]     // exactly at threshold: free
    [InlineData(12500, 0)]    // above threshold: free
    public void DeliveryFee_FollowsFreeAbove5000Rule(decimal subtotal, decimal expected)
        => Assert.Equal(expected, PricingRules.DeliveryFee(subtotal));

    [Fact]
    public void Total_IsSubtotalPlusDeliveryFee()
    {
        Assert.Equal(3249m, PricingRules.Total(2999m));
        Assert.Equal(5499m, PricingRules.Total(5499m));
    }

    [Fact]
    public void FormatPkr_UsesRupeeLabelAndThousandsSeparator()
        => Assert.Equal("Rs 12,500", PricingRules.FormatPkr(12500m));
}
