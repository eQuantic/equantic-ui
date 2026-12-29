using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;
using FieldComponent = eQuantic.UI.Components.Field;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHAT THE FIELDS' OWN LADDER STATES OF A SIZE REACHES A FIELD WHOLE (#815, #2570): the size's container over the field's,
/// its type and its icon size over what the field writes and its glyphs, its side padding, its gap and its outline width.
/// Layer by layer, so an instance's part beats the theme's size. Read from a Photon frame at the field's default size, the
/// large one, beside the SDK's own field.
/// </summary>
public class AFieldTakesWhatItsSizesStateTests
{
    private static readonly ColorToken Fill = new(Color.FromRgb(0x65, 0x43, 0x21));
    private static readonly ColorToken ValueInk = new(Color.FromRgb(0x12, 0x34, 0x56));
    private static readonly ColorToken GlyphInk = new(Color.FromRgb(0x23, 0x45, 0x67));

    private sealed record Frame(Rect Container, Rect Value, Rect Glyph, float Outline);

    private static InputTheme Inked() => new()
    {
        Rest = new FieldParts
        {
            Container = new PartStyle { Background = Fill },
            Input = new PartStyle { Foreground = ValueInk },
            Leading = new PartStyle { Foreground = GlyphInk },
        },
    };

    private static Frame Drawn(InputTheme? themed = null, InputTheme? style = null)
    {
        var theme = PhotonTheme.Instance.With(input: InputTheme.Merge(Inked(), themed));
        var field = new FieldComponent(new TextEntry("Ada", _ => { }, drawsPlaceholder: false), leading: new Icon(Icons.Search),
            style: style);
        var builder = new DisplayListBuilder();
        new PhotonHost(field, theme, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        }.RenderFrame(builder);
        var commands = builder.Build().Commands.ToArray();

        var fill = Fill.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var surface = commands.First(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == fill);
        var value = ValueInk.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var glyph = GlyphInk.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var words = commands.Where(c => c.Glyphs && c.Paint.Color == value)
            .Select(c => c.Transform.TransformBounds(c.Shape.Rect)).ToArray();
        // Headless, an icon is its placeholder disc: its ink at 0.3.
        var disc = commands.First(c => c.Paint.Color == glyph.WithOpacity(0.30f));
        var left = words.Min(r => r.X);
        var top = words.Min(r => r.Y);
        // A border is one command, its left width in the gradient's start.
        var stroke = commands.Where(c => c.Kind == DrawCommandKind.Border).Select(c => c.Paint.GradientStart.X)
            .DefaultIfEmpty(0).First();
        return new Frame(surface.Transform.TransformBounds(surface.Shape.Rect),
            new Rect(left, top, words.Max(r => r.X + r.Width) - left, words.Max(r => r.Y + r.Height) - top),
            disc.Transform.TransformBounds(disc.Shape.Rect), stroke);
    }

    private static InputTheme Ladder(ControlsTheme controls) => new() { Controls = controls };

    private static float GapBeforeTheValue(Frame frame) => frame.Value.X - (frame.Glyph.X + frame.Glyph.Width);

    [Fact]
    public void ASizesContainerIsLaidOverTheFields_AndItsTypeAndIconSizeReachWhatItWritesAndItsGlyphs()
    {
        var bare = Drawn();
        var sized = Drawn(Ladder(new ControlsTheme
        {
            Container = new SizeStyles
            {
                Large = new PartStyle { Padding = EdgeInsets.Symmetric(24, 0), Type = TypeStyle.OfSize(30, FontWeight.Regular, 0, TypeScaling.Linear(1, 2)), IconSize = 32 },
            },
        }));

        (sized.Glyph.X - sized.Container.X).Should().BeApproximately(1 + 24, 0.5f, "the padding inside the 1dp outline");
        sized.Glyph.Width.Should().BeApproximately(32, 0.5f);
        sized.Value.Height.Should().BeGreaterThan(bare.Value.Height + 8);
    }

    [Fact]
    public void ASizesSidePaddingGapAndOutlineWidthReachTheField()
    {
        var bare = Drawn();
        var sized = Drawn(Ladder(new ControlsTheme
        {
            PaddingX = new DensityLadder { Comfortable = new SizeLadder { Large = 30 } },
            Gap = new SizeLadder { Large = 26 },
            OutlineWidth = new SizeLadder { Large = 4 },
        }));

        (bare.Glyph.X - bare.Container.X).Should().BeApproximately(1 + 14, 0.5f);
        (sized.Glyph.X - sized.Container.X).Should().BeApproximately(4 + 30, 0.5f);
        GapBeforeTheValue(sized).Should().BeApproximately(26, 0.5f);
        bare.Outline.Should().BeApproximately(1, 0.01f);
        sized.Outline.Should().BeApproximately(4, 0.01f);
    }

    [Fact]
    public void AnInstancesPartBeatsTheThemesSize()
    {
        var themed = Ladder(new ControlsTheme
        {
            Container = new SizeStyles { Large = new PartStyle { Padding = EdgeInsets.Symmetric(24, 0) } },
        });
        var drawn = Drawn(themed, new InputTheme
        {
            Rest = new FieldParts { Container = new PartStyle { Padding = EdgeInsets.Symmetric(6, 0) } },
        });

        (drawn.Glyph.X - drawn.Container.X).Should().BeApproximately(1 + 6, 0.5f);
    }

    private static InputTheme RestatedParts(float? gap = null, float? side = null, ControlsTheme? ladder = null) => new()
    {
        Controls = ladder,
        Gap = gap,
        Rest = side is { } x ? new FieldParts { Container = new PartStyle { Padding = EdgeInsets.Symmetric(x, 0) } } : null,
    };

    private static ControlsTheme SidePaddingAndGap(float side, float gap) => new()
    {
        PaddingX = new DensityLadder { Comfortable = new SizeLadder { Large = side } },
        Gap = new SizeLadder { Large = gap },
    };

    [Fact]
    public void AnInstanceThatRestatesTheThemeSizesGap_KeepsItOverItsOwnLadder()
    {
        var drawn = Drawn(Ladder(SidePaddingAndGap(30, 26)), RestatedParts(gap: 26, ladder: SidePaddingAndGap(50, 40)));

        GapBeforeTheValue(drawn).Should().BeApproximately(26, 0.5f);
    }

    [Fact]
    public void AnInstanceThatRestatesTheThemeSizesPadding_KeepsItOverItsOwnLadder()
    {
        var drawn = Drawn(Ladder(SidePaddingAndGap(30, 26)), RestatedParts(side: 30, ladder: SidePaddingAndGap(50, 40)));

        (drawn.Glyph.X - drawn.Container.X).Should().BeApproximately(1 + 30, 0.5f);
    }

    /// <summary>A theme carries the SDK's values (<c>With</c> lays a slot over them), so a padding of it equal to the SDK's
    /// is not told apart from one carried, and its own ladder's side padding is drawn.</summary>
    [Fact]
    public void AThemeThatRestatesTheSdksPaddingBesideItsLadder_TakesTheLadders()
    {
        var drawn = Drawn(RestatedParts(side: 14, ladder: SidePaddingAndGap(30, 26)));

        (drawn.Glyph.X - drawn.Container.X).Should().BeApproximately(1 + 30, 0.5f);
        GapBeforeTheValue(drawn).Should().BeApproximately(26, 0.5f);
    }

    [Fact]
    public void ASearchFieldsClearButtonTakesTheSizeLayerByLayer()
    {
        var theme = PhotonTheme.Instance.With(input: Ladder(new ControlsTheme
        {
            Container = new SizeStyles { Medium = new PartStyle { Height = 52, IconSize = 32 } },
        }));
        var field = new SearchField("Ada", _ => { }, style: new InputTheme
        {
            Rest = new FieldParts { Trailing = new PartStyle { Foreground = GlyphInk, IconSize = 18 } },
        });
        var builder = new DisplayListBuilder();
        var host = new PhotonHost(field, theme, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        host.RenderFrame(builder);

        var glyph = GlyphInk.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);
        var disc = builder.Build().Commands.ToArray().First(c => c.Paint.Color == glyph);
        disc.Transform.TransformBounds(disc.Shape.Rect).Width.Should().BeApproximately(18, 0.5f, "the instance's part");
        host.Semantics().Single(stop => stop.Label == SdkStrings.ClearSearch).Bounds.Height
            .Should().BeApproximately(52, 0.5f, "the button takes the pill's height");
    }
}
