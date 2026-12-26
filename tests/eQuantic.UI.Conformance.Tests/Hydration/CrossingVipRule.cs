namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>The one class that prices, which alone calls the purchase's own code.</summary>
public sealed class CrossingVipRule : ICrossingRule
{
    public string Price(CrossingPurchase purchase) => purchase.Discount();
}
