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

    public static IAppTheme Of(IAppTheme inner, params (string Member, ColorToken? Colour)[] colours)
    {
        var theme = Create<IAppTheme, RecolouredTheme>();
        var proxy = (RecolouredTheme)(object)theme;
        proxy._inner = inner;
        proxy._colours = colours.ToDictionary(colour => $"get_{colour.Member}", colour => colour.Colour, StringComparer.Ordinal);
        return theme;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
        _colours.TryGetValue(targetMethod!.Name, out var colour) ? colour : targetMethod.Invoke(_inner, args);
}
