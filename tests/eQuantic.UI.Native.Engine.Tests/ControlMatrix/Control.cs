using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>One control of <see cref="ComponentCatalog"/>, how it is built, and the axes it accepts, with why an
/// axis it seems to have is not one; or why it cannot be built.</summary>
internal sealed record Control(Type Type, ConstructorInfo? Constructor, object?[] Arguments,
    Func<VisualNode>? Override, Axis? Variant, Axis? Size, string? VariantWhy, string? SizeWhy, string? Unbuilt)
{
    public string Name => Type.FullName!.StartsWith("eQuantic.UI.", StringComparison.Ordinal)
        ? Type.FullName["eQuantic.UI.".Length..]
        : Type.FullName;
}
