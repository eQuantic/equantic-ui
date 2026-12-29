using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
// The test project has a record of its own named Control (the control matrix's).
using ControlNode = eQuantic.UI.Primitives.Control;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A control's parts follow whether its entry holds text, and a state changes the type of the text its box hands down
/// (#3010), on Photon. The web half is <c>PopulatedStateRealizerTests</c>.
/// </summary>
public class PopulatedStateNativeTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static ColorToken Solid(byte r) => new(Color.FromRgb(r, 0x40, 0x60));

    private static readonly ColorToken Empty = Solid(0x10), Full = Solid(0x20), Ink = Solid(0x30);

    private static PhotonHost Host(VisualNode root) =>
        new(root, Theme, TestSettings.Light, 300, 200) { SmoothScroll = false };

    private static DrawCommand[] Frame(PhotonHost host, double time = 0)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, time);
        return builder.Build().Commands.ToArray();
    }

    private static Box Part() => new(new BoxStyle
    {
        Width = 100,
        Height = 20,
        Background = Empty,
        Populated = new StyleDiff { Background = Full },
    });

    private static Column Stacked(params VisualNode[] children)
    {
        var column = new Column(gap: 0) { Cross = CrossAlign.Start };
        foreach (var child in children)
            column.Add(child);
        return column;
    }

    private static Color At(DrawCommand[] frame, float y) => frame
        .Single(c => c.Kind == DrawCommandKind.FillRRect && c.Shape.Rect.Y == y && c.Shape.Rect.Height == 20)
        .Paint.Color;

    private static Color Of(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    [Theory]
    [InlineData("", null, false)]
    [InlineData("Ada", null, true)]
    [InlineData("", true, true)]
    [InlineData("Ada", false, false)]
    public void ABoxInAControl_FollowsItsEntry_OrWhatTheControlSays(string value, bool? said, bool populated)
    {
        var host = Host(new ControlNode(Stacked(Part(), new TextEntry(value)), populated: said));

        At(Frame(host), 0).Should().Be(Of(populated ? Full : Empty));
    }

    [Fact]
    public void AnEntryOfAControlNestedInIt_IsThatControls()
    {
        var host = Host(new ControlNode(Stacked(Part(), new ControlNode(Stacked(Part(), new TextEntry("Ada"))))));
        var frame = Frame(host);

        At(frame, 0).Should().Be(Of(Empty));
        At(frame, 20).Should().Be(Of(Full));
    }

    [Fact]
    public void TypingIntoTheEntry_PopulatesTheControl_AndErasingItEmptiesIt()
    {
        var host = Host(new ControlNode(Stacked(Part(), new TextEntry("", _ => { }))));
        Frame(host);

        host.PressDown(10, 25);
        host.PressUp(10, 25);
        Frame(host);
        host.TextInput("a");
        var typed = Frame(host);
        host.KeyDown("Backspace");
        var erased = Frame(host);

        At(typed, 0).Should().Be(Of(Full));
        At(erased, 0).Should().Be(Of(Empty));
    }

    [Fact]
    public void TheTextThatStatesNoType_TakesTheStatesType_AndGlidesToIt()
    {
        var label = new Box(new BoxStyle
        {
            Width = 100,
            Background = Empty,
            Content = new ContentStyle { Type = new TypeStyle(16f, 24f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
            Populated = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
            Transition = new TransitionSpec(StyleChannels.Size, 200) { Easing = new Curve(0f, 0f, 1f, 1f) },
        }, new Text("Email"));
        var host = Host(new ControlNode(Stacked(label, new TextEntry("", _ => { }))));
        float Height(double time) => Frame(host, time)
            .First(c => c.Kind == DrawCommandKind.FillRRect && c.Shape.Rect.Width == 100).Shape.Rect.Height;

        Height(0).Should().Be(24);
        host.PressDown(10, 30);
        host.PressUp(10, 30);
        host.TextInput("a");

        Height(0).Should().Be(24, "the glide starts where it stood");
        Height(100).Should().Be(20, "half way");
        Height(400).Should().Be(16);
    }

    [Fact]
    public void ATextThatStatesItsOwnRole_KeepsIt()
    {
        var host = Host(new ControlNode(new Box(new BoxStyle
        {
            Width = 100,
            Background = Empty,
            Populated = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
        }, new Text("Email", role: TypeRole.BodyL)), populated: true));

        Frame(host).Single(c => c.Kind == DrawCommandKind.FillRRect && c.Shape.Rect.Width == 100).Shape.Rect.Height
            .Should().Be(Theme.Type(TypeRole.BodyL).LineHeight);
    }

    [Fact]
    public void TheGlyphs_AreRasterizedInTheTypeThatWasMeasured()
    {
        var rasterizer = new StyleRecordingRasterizer();
        var host = new PhotonHost(new ControlNode(new Box(new BoxStyle
        {
            Populated = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
        }, new Text("Email")), populated: true), Theme, TestSettings.Light, 300, 200)
        {
            SmoothScroll = false, TextRasterizer = rasterizer,
        };

        Frame(host);

        rasterizer.Styles.Should().NotBeEmpty().And.OnlyContain(drawn => drawn.Style.Size == 12f);
    }

    [Fact]
    public void AFaceAStatesTypeLeavesUnnamed_StaysTheOneOfTheStateUnderIt()
    {
        var brand = new FontFamily("Brand");
        var rasterizer = new StyleRecordingRasterizer();
        var label = new Box(new BoxStyle
        {
            Content = new ContentStyle { Type = new TypeStyle(16f, 24f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
            Populated = new StyleDiff
            {
                Type = new TypeStyle(12f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed, Italic: true, Family: brand),
            },
            Focus = new StyleDiff { Type = new TypeStyle(13f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
        }, new Text("Email"));
        var host = new PhotonHost(new ControlNode(Stacked(label, new TextEntry("Ada", _ => { }))), Theme,
            TestSettings.Light, 300, 200) { SmoothScroll = false, TextRasterizer = rasterizer };
        Frame(host);

        host.PressDown(10, 25);
        host.PressUp(10, 25);
        Frame(host);

        var drawn = rasterizer.Styles.Last(one => one.Text == "Email").Style;
        drawn.Size.Should().Be(13f, "the focus is laid over the text it holds");
        drawn.Family.Should().Be(brand, "the web's cascade keeps the face the state over it names none of");
        drawn.Italic.Should().BeTrue();
    }

    [Fact]
    public void AFaceIsTheFamilyAndTheMonoTogether()
    {
        TypeStyle Type(bool mono = false, FontFamily? family = null) =>
            new(12f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed, mono, Family: family);
        var brand = new FontFamily("Brand");
        var code = new ActiveStates(null, new StyleDiff { Type = Type(family: brand) }, null,
            new StyleDiff { Type = Type(mono: true) }, null).TypeOver(Type())!.Value;
        var named = new ActiveStates(null, new StyleDiff { Type = Type(mono: true) }, null,
            new StyleDiff { Type = Type(family: brand) }, null).TypeOver(Type())!.Value;

        (code.Family, code.Mono).Should().Be((null, true), "a state in the code face replaces the family under it");
        (named.Family, named.Mono).Should().Be((brand, false));
    }

    private sealed class StyleRecordingRasterizer : ITextRasterizer
    {
        public List<(string Text, TypeStyle Style)> Styles { get; } = [];

        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth,
            int maxLines, float scale, TextAlignment align)
        {
            Styles.Add((content, style));
            return new TextRaster(4, 4, new byte[16]);
        }
    }

    [Fact]
    public void AnEntry_TakesTheInkItsBoxHandsDown()
    {
        var host = Host(new Box(new BoxStyle { Foreground = Ink }, new TextEntry("Ada")));

        Frame(host).Should().Contain(c => c.Paint.Color.R == Of(Ink).R && c.Paint.Color.G == Of(Ink).G);
    }

    [Fact]
    public void AReadOnlyEntry_KeepsItsTextAndItsHandlerHearsNothing()
    {
        var heard = new List<string>();
        var host = Host(new TextEntry("Ada", heard.Add, readOnly: true));
        Frame(host);

        host.PressDown(10, 10);
        host.PressUp(10, 10);
        Frame(host);
        host.KeyDown("a", KeyModifiers.Command);
        host.TextInput("x");
        host.KeyDown("Backspace");
        Frame(host);

        heard.Should().BeEmpty();
        host.Semantics().Single(stop => stop.Role == SemanticRole.TextField).Value.Should().Be("Ada");
    }

    // One box for each state that lies over the populated look, each with that state's fill.
    private static readonly ColorToken Under = Solid(0x40);

    private static Box Over(Func<BoxStyle, BoxStyle> state) => new(state(Part().Style));

    [Theory]
    [InlineData("hover", 0)]
    [InlineData("focus", 20)]
    [InlineData("pressed", 40)]
    public void ThePopulatedLook_LiesUnderHoverFocusAndPressed(string state, float box)
    {
        var host = Host(new ControlNode(Stacked(
            Over(style => style with { Hover = new StyleDiff { Background = Under } }),
            Over(style => style with { Focus = new StyleDiff { Background = Under } }),
            Over(style => style with { Pressed = new StyleDiff { Background = Under } }),
            new TextEntry("Ada", _ => { }))));
        At(Frame(host), box).Should().Be(Of(Full));

        if (state == "hover") host.PointerMove(10, 5);
        else
        {
            host.PressDown(10, 70);
            if (state == "focus")
            {
                host.PressUp(10, 70);
                host.PointerMove(250, 150);
            }
        }

        At(Frame(host), box).Should().Be(Of(Under));
    }

    [Fact]
    public void ADisabledControl_ThatHoldsAValue_IsPopulated()
    {
        var host = Host(new ControlNode(Stacked(Part(), new TextEntry("Ada", disabled: true)), disabled: true));

        At(Frame(host), 0).Should().Be(Of(Full));
    }

    [Fact]
    public void ATextStillBeingComposed_PopulatesTheControl()
    {
        var host = Host(new ControlNode(Stacked(Part(), new TextEntry("", _ => { }))));
        Frame(host);
        host.PressDown(10, 25);
        host.PressUp(10, 25);
        Frame(host);

        host.SetMarkedText("a").Should().BeTrue();

        At(Frame(host), 0).Should().Be(Of(Full));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void AReadOnlyEntry_TakesNoComposition(bool readOnly, bool taken)
    {
        var host = Host(new TextEntry("Ada", _ => { }, readOnly: readOnly));
        Frame(host);
        host.PressDown(10, 10);
        host.PressUp(10, 10);
        Frame(host);

        host.SetMarkedText("x").Should().Be(taken);
    }

    [Fact]
    public void TheCaret_IsDrawnInTheColourItsBoxHandsDown()
    {
        var caret = Solid(0x70);
        var host = Host(new Box(new BoxStyle { Foreground = Ink, Content = new ContentStyle { Caret = caret } },
            new TextEntry("Ada", _ => { })));
        Frame(host);
        host.PressDown(10, 10);
        host.PressUp(10, 10);

        Frame(host).Should().ContainSingle(c => c.Kind == DrawCommandKind.FillRRect && c.Shape.Rect.Width == 2)
            .Which.Paint.Color.Should().Be(Of(caret));
    }

    [Theory]
    [InlineData("Email", "name@example.com", "Email", "name@example.com")]
    [InlineData(null, "name@example.com", "name@example.com", null)]
    [InlineData("Search", "Search", "Search", null)]
    public void AFieldSaysItsPlaceholder_BesideItsName_AndOnce(string? label, string placeholder, string name,
        string? said)
    {
        var host = Host(new TextEntry("", label: label, placeholder: placeholder));
        Frame(host);

        var field = host.Semantics().Single(node => node.Role == SemanticRole.TextField);

        (field.Label, field.Placeholder).Should().Be((name, said));
    }

    [Fact]
    public void AFieldThatDrawsItsOwnPlaceholder_ExcludesThatText_AndItIsSaidOnce()
    {
        var drawn = new Text("name@example.com", excludeFromSemantics: true);
        var host = Host(Stacked(drawn,
            new TextEntry("", label: "Email", placeholder: "name@example.com", drawsPlaceholder: false)));
        Frame(host);

        host.Semantics().SelectMany(node => new[] { node.Label, node.Placeholder })
            .Should().ContainSingle(words => words == "name@example.com");
    }
}
