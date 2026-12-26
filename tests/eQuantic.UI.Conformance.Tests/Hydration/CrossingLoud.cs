namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>Reads its base's name in capitals and writes it there, on <see cref="CrossingOverridesPage"/>.</summary>
public sealed class CrossingLoud : CrossingNamed
{
    public override string Name { get => base.Name.ToUpperInvariant(); set => base.Name = value; }
}
