namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A record whose one constructor is written out, over a property its base keeps a value of.</summary>
public sealed record CrossingCircle : CrossingShape
{
    public CrossingCircle(int radius)
    {
        Radius = radius;
    }

    public int Radius { get; }

    public override string Kind { get; init; } = "circle";
}
