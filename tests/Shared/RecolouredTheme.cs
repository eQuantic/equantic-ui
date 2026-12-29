using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// A theme that is another in everything but the colours a case names (#2310, #2311): the brand a section of a screen
/// wraps itself in. It answers the member named and forwards every other one, the interface's defaults included, so a
/// member a theme grows later is the inner theme's here with nothing to add.
/// <code>RecolouredTheme.Of(app, (nameof(IAppTheme.TextPrimary), ink), (nameof(IAppTheme.OnSelection), null))</code>
/// </summary>
public class RecolouredTheme : DispatchProxy
{
    private IAppTheme _inner = PhotonTheme.Instance;
    private Dictionary<string, ColorToken?> _colours = [];
    private (Variant Of, Func<VariantColors, VariantColors> Changed)? _variant;

    public static IAppTheme Of(IAppTheme inner, params (string Member, ColorToken? Colour)[] colours)
    {
        var theme = Create<IAppTheme, RecolouredTheme>();
        var proxy = (RecolouredTheme)(object)theme;
        proxy._inner = inner;
        proxy._colours = colours.ToDictionary(colour => $"get_{colour.Member}", colour => colour.Colour, StringComparer.Ordinal);
        return theme;
    }

    /// <summary>The theme that is <paramref name="inner"/> in everything but the colours it answers for one variant.</summary>
    public static IAppTheme Of(IAppTheme inner, Variant variant, Func<VariantColors, VariantColors> changed)
    {
        var theme = Of(inner);
        ((RecolouredTheme)(object)theme)._variant = (variant, changed);
        return theme;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (_colours.TryGetValue(targetMethod!.Name, out var colour)) return colour;
        var answer = targetMethod.Invoke(_inner, args);
        return answer is VariantColors colours && _variant is { } variant && variant.Of.Equals(args![0])
            ? variant.Changed(colours)
            : answer;
    }
}
