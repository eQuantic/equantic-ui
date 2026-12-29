using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE ROOM AROUND A FIELD'S PARTS IS THE THEME'S (#815): the padding of the label over the container and of the supporting
/// line and the count under it, laid beside the gaps the slot states, and the container's own width and height, as a
/// button takes its container's. Material 3 states 4dp at each side of a label above and 16dp at each side of the
/// supporting line (Compose's <c>AboveLabelHorizontalPadding</c> and <c>TextFieldPadding</c>), and Spectrum a field 240px
/// wide. Read from a Photon frame.
/// </summary>
public class AFieldSpacesAndSizesItsPartsAsTheThemeSaysTests
{
    private static readonly ColorToken Fill = new(Color.FromRgb(0x65, 0x43, 0x21));
    private static readonly ColorToken LabelInk = new(Color.FromRgb(0x12, 0x34, 0x56));
    private static readonly ColorToken HelpInk = new(Color.FromRgb(0x23, 0x45, 0x67));
    private static readonly ColorToken CountInk = new(Color.FromRgb(0x34, 0x56, 0x78));

    private sealed record Frame(Rect Container, Rect Label, Rect Help, Rect Count);

    private static Frame Drawn(PartStyle? container = null, EdgeInsets? label = null, EdgeInsets? supporting = null)
    {
        var style = new InputTheme
        {
            Rest = new FieldParts
            {
                Container = (container ?? new PartStyle()) with { Background = Fill },
                Label = new PartStyle { Foreground = LabelInk, Padding = label },
                Supporting = new PartStyle { Foreground = HelpInk, Padding = supporting },
                Counter = new PartStyle { Foreground = CountInk, Padding = supporting },
            },
        };
        var field = new TextInput("Ada", _ => { }, title: "Name", helper: "Help", counter: new Text("3/10"), style: style);
        var builder = new DisplayListBuilder();
        new PhotonHost(field, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        }.RenderFrame(builder);
        var commands = builder.Build().Commands.ToArray();

        var fill = Fill.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var surface = commands.First(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == fill);
        Rect Words(ColorToken token)
        {
            var ink = token.Resolve(ThemeMode.Light, ContrastLevel.Standard);
            var glyphs = commands.Where(c => c.Glyphs && c.Paint.Color == ink)
                .Select(c => c.Transform.TransformBounds(c.Shape.Rect)).ToArray();
            glyphs.Should().NotBeEmpty();
            var left = glyphs.Min(r => r.X);
            var top = glyphs.Min(r => r.Y);
            return new Rect(left, top, glyphs.Max(r => r.X + r.Width) - left, glyphs.Max(r => r.Y + r.Height) - top);
        }

        return new Frame(surface.Transform.TransformBounds(surface.Shape.Rect), Words(LabelInk), Words(HelpInk), Words(CountInk));
    }

    private static float Bottom(Rect rect) => rect.Y + rect.Height;

    private static float Right(Rect rect) => rect.X + rect.Width;

    [Fact]
    public void ALabelOverTheContainerTakesItsPadding_BesideTheGap()
    {
        var bare = Drawn();
        var padded = Drawn(label: new EdgeInsets(20, 2, 0, 3));

        (padded.Label.X - bare.Label.X).Should().BeApproximately(20, 0.5f);
        (padded.Label.Y - bare.Label.Y).Should().BeApproximately(2, 0.5f);
        (padded.Container.Y - Bottom(padded.Label)).Should().BeApproximately(bare.Container.Y - Bottom(bare.Label) + 3, 0.5f);
    }

    [Fact]
    public void TheSupportingLineAndTheCountTakeTheirPadding_BesideTheGap()
    {
        var bare = Drawn();
        var padded = Drawn(supporting: new EdgeInsets(16, 4, 12, 0));

        (padded.Help.X - bare.Help.X).Should().BeApproximately(16, 0.5f);
        (padded.Help.Y - Bottom(padded.Container)).Should().BeApproximately(bare.Help.Y - Bottom(bare.Container) + 4, 0.5f);
        (Right(padded.Container) - Right(padded.Count)).Should().BeApproximately(Right(bare.Container) - Right(bare.Count) + 12, 0.5f);
        (padded.Count.Y - Bottom(padded.Container)).Should().BeApproximately(bare.Count.Y - Bottom(bare.Container) + 4, 0.5f);
    }

    [Fact]
    public void AContainersWidthIsTheFields_AndItsHeightReplacesTheLadders()
    {
        var bare = Drawn();
        var sized = Drawn(new PartStyle { Width = 240, Height = 52 });

        bare.Container.Width.Should().BeApproximately(400, 0.5f);
        bare.Container.Height.Should().BeApproximately(48, 0.5f);
        sized.Container.Width.Should().BeApproximately(240, 0.5f);
        sized.Container.Height.Should().BeApproximately(52, 0.5f);
        Right(sized.Count).Should().BeLessThanOrEqualTo(Right(sized.Container) + 0.5f, "the line under the field is as wide as it");
    }
}
