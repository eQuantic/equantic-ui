using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.Golden;

/// <summary>
/// A page of pictures in boxes that clip them to round corners (#3422). Each picture is of one colour, so that what a
/// backend draws, and what a browser does of the same boxes, differ in their corners or in nothing.
/// </summary>
internal static class RoundPictures
{
    private const string Blue = "#409CFF", Orange = "#FF7A3D", Green = "#34C782", Pink = "#E8639A";
    private static readonly ColorToken Slate = new(Color.FromRgb(0x18, 0x1A, 0x20)), White = new(Color.White);

    /// <summary>A loader whose sources are colours.</summary>
    private sealed class Colours : IImageLoader
    {
        public RgbaImage? Load(string source)
        {
            var (r, g, b) = (Channel(source, 1), Channel(source, 3), Channel(source, 5));
            return new RgbaImage(2, 2, [r, g, b, 255, r, g, b, 255, r, g, b, 255, r, g, b, 255]);
        }

        private static byte Channel(string colour, int at) => Convert.ToByte(colour.Substring(at, 2), 16);
    }

    public static void Draw(DisplayListBuilder builder) =>
        new PhotonHost(Page(), PhotonTheme.Instance, TestSettings.Light, GoldenScenes.Width, GoldenScenes.Height)
        {
            ImageLoader = new Colours(),
        }.RenderFrame(builder);

    private static VisualNode Page()
    {
        var page = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        page.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = Slate }));
        page.Add(At(8, 8, Frame(64, 48, 16), Picture(Blue)));
        page.Add(At(88, 8, Frame(64, 48, 16) with { Border = new Border(4, White) }, Picture(Orange)));
        page.Add(At(8, 64, Frame(40, 48, 9), Four()));
        page.Add(At(56, 64, Frame(40, 48, 20), Picture(Green, 6)));
        page.Add(At(104, 64, Frame(48, 48, 12),
            new ScrollView(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 96 }, Picture(Pink))) { Height = SizeValue.Fill }));
        return page;
    }

    private static Positioned At(float x, float y, BoxStyle style, VisualNode child) =>
        new(new Box(style, child)) { Start = x, Top = y };

    private static BoxStyle Frame(float width, float height, float radius) =>
        new() { Width = width, Height = height, CornerRadius = new CornerRadii(radius), Clip = true };

    private static Image Picture(string colour, float radius = 0) =>
        new(colour, SizeValue.Fill, SizeValue.Fill, ImageFit.Cover, cornerRadius: new CornerRadii(radius));

    private static Column Four()
    {
        var rows = new Column(gap: 2) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        foreach (var (start, end) in new[] { (Blue, Orange), (Green, Pink) })
        {
            var row = new Row(gap: 2) { Width = SizeValue.Fill, Height = 23 };
            row.Add(new Box(new BoxStyle { Width = 19, Height = 23 }, Picture(start)));
            row.Add(new Box(new BoxStyle { Width = 19, Height = 23 }, Picture(end)));
            rows.Add(row);
        }
        return rows;
    }
}
