using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>One cell of a control's matrix: a variant, a size and a density.</summary>
internal readonly record struct Cell(Variant? Variant, SizeVariant? Size, Density Density)
{
    public override string ToString() => string.Join(" · ",
        new[] { Variant?.ToString(), Size?.ToString(), Density.ToString() }.Where(part => part is not null));
}
