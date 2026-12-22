using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The geometry of an <see cref="OpacityGradient"/> on the node's bounds, as the <see cref="Paint"/> a masked layer
/// carries (#1938): each kind answers through the vocabulary's own formulas, <see cref="LinearOpacityGradient.Axis"/>
/// and <see cref="RadialOpacityGradient.Radii"/>, moved to where the node stands, so Photon decides nothing the
/// vocabulary does not and a kind added to the closed set is a build error here.
/// <para>
/// The paint carries geometry only: the opacities come from the stop texture, so its two colours are never mixed and
/// its <see cref="GradientInterpolation"/> (#1956) decides nothing. It takes <see cref="GradientInterpolation.Straight"/>,
/// the value a paint built with no interpolation holds.
/// </para>
/// </summary>
internal sealed class OpacityMaskGeometry : IOpacityGradientVisitor<Rect, Paint>
{
    /// <summary>The one instance there needs to be: it holds nothing.</summary>
    internal static readonly OpacityMaskGeometry Shared = new();

    private OpacityMaskGeometry() { }

    public Paint Visit(LinearOpacityGradient gradient, Rect bounds)
    {
        var (start, end) = gradient.Axis(bounds.Size);
        return Paint.Linear(new Point(bounds.X + start.X, bounds.Y + start.Y),
            new Point(bounds.X + end.X, bounds.Y + end.Y), Color.Black, Color.Black, GradientInterpolation.Straight);
    }

    public Paint Visit(RadialOpacityGradient gradient, Rect bounds)
    {
        var radii = gradient.Extent.RadiiOn(gradient.Center, bounds.Size);
        var center = new Point(bounds.X + gradient.Center.X * bounds.Width, bounds.Y + gradient.Center.Y * bounds.Height);
        return Paint.Radial(center, radii.Width, radii.Height, Color.Black, Color.Black, GradientInterpolation.Straight);
    }
}
