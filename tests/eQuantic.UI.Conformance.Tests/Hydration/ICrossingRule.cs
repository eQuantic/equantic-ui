namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>What prices a purchase, whichever class it is.</summary>
public interface ICrossingRule
{
    string Price(CrossingPurchase purchase);
}
