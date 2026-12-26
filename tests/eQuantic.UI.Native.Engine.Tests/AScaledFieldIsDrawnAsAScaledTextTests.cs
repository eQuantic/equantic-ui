using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A field's text under a scale is as sharp as a <see cref="Text"/> under the same scale (#2430), which is rasterized at
/// the scale it is drawn at (#2342), and its caret stands where it stands with no scale: the text is measured at the
/// device's scale and only drawn at the other. With or without a scale, the words are on the line a <see cref="Text"/>'s
/// are: Core Text draws ink above the line box, and a field that left it out drew its words 1dp too low.
/// </summary>
public class AScaledFieldIsDrawnAsAScaledTextTests(ITestOutputHelper output)
{
    public enum Target { Reference, Metal }

    private const string Words = "Field guide";
    private const int Width = 700;
    private const int Height = 220;

    private static PhotonHost Host(VisualNode shown, float scale)
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        page.Add(new Box(new BoxStyle { Padding = EdgeInsets.All(40) },
            new Box(new BoxStyle { Width = 140, Transform = scale == 1 ? null : Transform2D.Scale(scale) }, shown)));
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, Width / 2f, Height / 2f, new CoreTextService())
        {
            TextRasterizer = new CoreTextService(),
            RenderScale = 2,
        };
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static byte[] Pixels(Target target, VisualNode shown, float scale)
    {
        var builder = new DisplayListBuilder();
        Host(shown, scale).RenderFrame(builder);
        using IRenderBackend backend = target == Target.Metal ? new MetalBackend() : new ReferenceBackend();
        using var surface = backend.CreateSurface(Width, Height);
        backend.Render(builder.Build(), surface);
        var bytes = new byte[Width * Height * 4];
        surface.ReadPixelsSrgb(bytes);
        return bytes;
    }

    [SkippableTheory]
    [InlineData(Target.Reference, 1f)]
    [InlineData(Target.Reference, 1.5f)]
    [InlineData(Target.Metal, 1f)]
    [InlineData(Target.Metal, 1.5f)]
    public void AFieldsText_IsTheTextsPixels(Target target, float scale)
    {
        Skip.IfNot(OperatingSystem.IsMacOS(), "Core Text sets the words.");
        if (target == Target.Metal) Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host.");

        var field = Pixels(target, new TextEntry(Words, _ => { }), scale);
        var text = Pixels(target, new Text(Words, TypeRole.BodyL), scale);

        var ground = text[1];
        var (ink, off) = (0, 0);
        for (var i = 1; i < text.Length; i += 4)
        {
            if (Math.Abs(text[i] - ground) > 8) ink++;
            if (Math.Abs(text[i] - field[i]) > 8) off++;
        }
        output.WriteLine($"{target} at {scale}: {off} pixels differ of {ink} with ink");
        ink.Should().BeGreaterThan(500, "the words are drawn");
        off.Should().Be(0, "a field's glyphs are rasterized as a text's are");
    }

    /// <summary>The caret's left edge from the field's, in dp, after a press <paramref name="along"/> dp into it.</summary>
    private static float CaretAfterAPress(float scale, float along)
    {
        var host = Host(new TextEntry(Words, _ => { }), scale);
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        host.PressDown(field.X + scale * along, field.Y + field.Height / 2);
        host.PressUp(field.X + scale * along, field.Y + field.Height / 2);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        host.CaretVisible.Should().BeTrue();
        // The caret is the last thing a field draws, 2dp wide, in the field's own space: the transform is beside it.
        var caret = builder.Build().Commands.ToArray()
            .Last(command => command.Kind == DrawCommandKind.FillRRect && MathF.Abs(command.Shape.Rect.Width - 2) < 0.6f);
        var words = builder.Build().Commands.ToArray().Last(command => command.Kind == DrawCommandKind.Texture);
        return caret.Shape.Rect.X - words.Shape.Rect.X;
    }

    [SkippableTheory]
    [InlineData(138f)]
    [InlineData(40f)]
    public void TheCaret_StandsWhereItStandsWithNoScale(float along)
    {
        Skip.IfNot(OperatingSystem.IsMacOS(), "Core Text sets the words.");

        var plain = CaretAfterAPress(1, along);
        plain.Should().BeGreaterThan(10, "the press is past the first letters");

        // Within the third of a dp a fill's edge moves to stand on a whole device pixel.
        CaretAfterAPress(1.5f, along).Should().BeApproximately(plain, 0.34f);
    }
}
