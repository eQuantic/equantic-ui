namespace eQuantic.UI.Primitives;

/// <summary>
/// Draws each kind of <see cref="Brush"/> (#2528). Implemented by a realizer and handed to
/// <see cref="Brush.Accept{TState, TResult}"/>, with whatever the drawing needs as
/// <typeparamref name="TState"/>.
/// </summary>
[NotAService]
public interface IBrushVisitor<in TState, out TResult>
{
    /// <summary>One colour.</summary>
    TResult Visit(SolidBrush brush, TState state);

    /// <summary>A gradient along a line.</summary>
    TResult Visit(LinearGradient gradient, TState state);

    /// <summary>A gradient out from a centre.</summary>
    TResult Visit(RadialGradient gradient, TState state);

    /// <summary>A grid of hairlines.</summary>
    TResult Visit(GridPattern pattern, TState state);

    /// <summary>A vector drawing repeated.</summary>
    TResult Visit(DrawingPattern pattern, TState state);

    /// <summary>A raster image repeated.</summary>
    TResult Visit(ImagePattern pattern, TState state);

    /// <summary>Brushes over one another.</summary>
    TResult Visit(LayeredBrush brush, TState state);
}
