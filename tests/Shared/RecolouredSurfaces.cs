using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>A theme wrapped by another that answers its two surfaces differently and forwards every other member,
/// the slots included, so a slot that names a surface's role is read through the wrapping theme.</summary>
public class RecolouredSurfaces : DispatchProxy
{
    private IAppTheme _inner = null!;
    private ColorToken _surface;
    private ColorToken _subtle;

    public static IAppTheme Over(IAppTheme inner, ColorToken surface, ColorToken subtle)
    {
        var theme = Create<IAppTheme, RecolouredSurfaces>();
        var proxy = (RecolouredSurfaces)(object)theme;
        (proxy._inner, proxy._surface, proxy._subtle) = (inner, surface, subtle);
        return theme;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod!.Name switch
    {
        "get_Surface" => _surface,
        "get_SurfaceSubtle" => _subtle,
        _ => targetMethod.Invoke(_inner, args),
    };
}
