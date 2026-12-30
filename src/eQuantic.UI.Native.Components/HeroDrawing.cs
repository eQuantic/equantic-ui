using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a Hero of a flight looked like (#1561): what a <see cref="HeroPicture"/> knows its drawing by on Photon.
/// </summary>
/// <param name="Picture">The Hero's child, as it was drawn.</param>
/// <param name="Bounds">The box it was drawn in, in device space.</param>
internal sealed record HeroDrawing(Picture Picture, Rect Bounds)
{
    /// <summary>Whether the flight is drawing with it now. A node an app kept from a builder and shows on its page draws
    /// nothing there.</summary>
    public bool Shows { get; set; }

    /// <summary>Draws it over <paramref name="box"/>, in the builder's own space: scaled the same on both axes to cover
    /// it, centred, and clipped to it.</summary>
    public void Fill(DisplayListBuilder builder, Rect box)
    {
        if (!Shows || Bounds.IsEmpty || box.IsEmpty) return;
        var scale = MathF.Max(box.Width / Bounds.Width, box.Height / Bounds.Height);
        var fit = Matrix2D.Translation(-Bounds.X, -Bounds.Y) * Matrix2D.Scale(scale, scale)
            * Matrix2D.Translation(box.X + (box.Width - Bounds.Width * scale) / 2,
                box.Y + (box.Height - Bounds.Height * scale) / 2);
        builder.PushClip(new RRect(box));
        builder.DrawPicture(Picture, fit * builder.CurrentTransform);
        builder.PopClip();
    }
}
