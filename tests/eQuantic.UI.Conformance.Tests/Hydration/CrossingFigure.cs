namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class another derives from, held as itself on <see cref="CrossingKeptPage"/>.</summary>
public class CrossingFigure
{
    public string Name { get; set; } = "";

    public virtual double Area() => 0;
}
