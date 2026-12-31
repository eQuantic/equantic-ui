using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// Children laid out by delegates written in C# (#1556): a masonry grid whose height follows its tiles and a radial
/// menu, the same two the web dashboard's <c>/layout</c> page lays out, run here in Photon's layout pass. And two
/// components of the app's own, each written once for both samples: a progress ring, and the brand its theme carries.
/// </summary>
public static partial class Gallery
{
    private static readonly float[] TileHeights = [120, 64, 96, 140, 72, 88, 110];
    private static readonly string[] RadialActions = ["copy", "move", "share", "pin", "tag", "drop"];

    private static VisualNode CustomLayouts(IAppTheme theme)
    {
        var column = Column(Space.S3);
        column.Add(Caption(theme,
            "A masonry grid puts each tile under the shortest column and is as tall as the tallest one; "
            + "a radial menu sets its actions on a circle. Each is one C# class, a MultiChildLayoutDelegate."));
        column.Add(Box(new BoxStyle { Width = 600 }, CustomMultiChildLayout(new MasonryLayout(columns: 3, gap: 12),
            children: [.. TileHeights.Select((height, i) => LayoutId(i, Tile(theme, $"tile {i + 1}", height)))])));
        column.Add(Box(new BoxStyle { Width = 240, Height = 240 }, CustomMultiChildLayout(new RadialLayout(radius: 88),
            children: [.. RadialActions.Select((action, i) => LayoutId(i, Tile(theme, action, 48)))])));
        column.Add(Caption(theme,
            "A ring of the app's own moves its sweep to its progress: an AnimatedBuilder hands a Canvas the value on "
            + "its way, frame by frame, from the same C# file the web dashboard draws."));
        column.Add(SweepRing());
        column.Add(Caption(theme,
            "A live dot pulses and a typing line's dots fade in turn: LoopMotion scales and fades on a curve, back and "
            + "forth and a phase apart, from the same C# file the web dashboard draws."));
        column.Add(LiveIndicators());
        column.Add(Caption(theme,
            "And colours of the app's own: the brand its theme carries, read with context.Theme.Value<BrandInks>(), "
            + "each colour following the mode and the system's contrast, from the same C# file the web's /colors draws."));
        column.Add(BrandSpecimen());
        column.Add(Caption(theme,
            "And pictures that take the width their layout gives them, from the same C# file the web dashboard draws on "
            + "/pictures. A Photon app has no web root to read them from, so their sizes are stated here."));
        column.Add(PictureFrames(Picture("portrait.jpg", 1080, 1447), Picture("workshop.jpg", 960, 717)));
        return Section(theme, "Custom layout", column);
    }

    /// <summary>A picture the app carries beside itself, at the size its file states.</summary>
    private static ImageSource Picture(string name, float width, float height) =>
        new(Path.Combine(AppContext.BaseDirectory, "Pictures", name), width, height);

    private static VisualNode Tile(IAppTheme theme, string name, float height) =>
        Box(new BoxStyle
        {
            Height = height,
            MinWidth = 48,
            Padding = EdgeInsets.All(Space.S2),
            Background = theme.SurfaceSubtle,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Medium)),
        }, Text(name, TypeRole.Label));
}
