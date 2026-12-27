namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class that keeps the name it was made with beside the one it is given, on <see cref="CrossingKeptPage"/>.</summary>
public sealed class CrossingRenamed(string name)
{
    private readonly string _original = name;

    public string Name { get; set; } = name;

    public bool Changed() => _original != Name;
}
