using System.Text.Json;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Material 3's selection controls as a browser draws them (#2998), each state through <see cref="Simulated"/>: the
/// same numbers <c>MaterialSelectionControlsTests</c> reads from Photon's display list.
/// </summary>
public class MaterialSelectionControlsInTheBrowserTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;

    private sealed record Drawn(float X, float Y, float Width, float Height, string Fill, string Outline);

    private static Drawn[] Draw(string chrome, VisualNode control)
    {
        var page = new Column(gap: 0) { Padding = EdgeInsets.All(40), Width = 300 };
        page.Add(control);
        var sink = new StyleSink();
        var lowered = HtmlRenderer.RenderNode(WebRealizer.Lower(page, M, TypeScale.None, sink).Render());
        var html = "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(M) + sink.Css
            + "</style><style>*{transition:none!important}:root{color-scheme:light!important}</style><body style=\"margin:0\">" + lowered
            + "<pre id=out></pre><script>document.getElementById('out').textContent='RESULT'+JSON.stringify("
            + "[...document.body.querySelectorAll('*:not(pre):not(script)')].map(e=>{const r=e.getBoundingClientRect();"
            + "return {X:r.x,Y:r.y,Width:r.width,Height:r.height,Fill:getComputedStyle(e).backgroundColor,"
            + "Outline:parseFloat(getComputedStyle(e).borderTopWidth)>0?getComputedStyle(e).borderTopColor:''}}))+'END';</script>";
        var reported = HeadlessChrome.Reported(chrome, html);
        return JsonSerializer.Deserialize<Drawn[]>(reported)!;
    }

    /// <summary>The element of a size that paints, else the first of it: a node's wrappers share its box.</summary>
    private static Drawn Sized(Drawn[] drawn, float width, float height)
    {
        var sized = drawn.Where(d => Is(d, width, height)).ToArray();
        return sized.FirstOrDefault(Paints) ?? sized.First();
    }

    private static bool Is(Drawn d, float width, float height) =>
        Math.Abs(d.Width - width) < 0.5f && Math.Abs(d.Height - height) < 0.5f;

    private static bool Paints(Drawn d) => d.Fill != "rgba(0, 0, 0, 0)" || d.Outline != "";

    /// <summary>A colour as the browser computes it.</summary>
    private static string Css(ColorToken token, float opacity = 1)
    {
        var colour = token.WithOpacity(opacity).Resolve(ThemeMode.Light, ContrastLevel.Standard);
        return colour.A == 255
            ? $"rgb({colour.R}, {colour.G}, {colour.B})"
            : string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"rgba({colour.R}, {colour.G}, {colour.B}, {Math.Round(colour.A / 255.0, 3)})");
    }

    private static VisualNode As(SimulatedState state, VisualNode control) =>
        state == SimulatedState.None ? control : new Simulated(state, control);

    [SkippableTheory]
    [InlineData(false, SimulatedState.None, 16, 16, true)]
    [InlineData(true, SimulatedState.None, 24, 36, true)]
    [InlineData(true, SimulatedState.None, 24, 36, false)] // In a column that stretches it (#3103).
    [InlineData(false, SimulatedState.Pressed, 28, 16, true)]
    [InlineData(true, SimulatedState.Pressed, 28, 36, true)]
    public void ASwitchsHandle_HasItsStatesSizeAboutOneCentre(bool on, SimulatedState state, float side, float centre, bool inARow)
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var control = As(state, new Switch(on, () => { }));
        var drawn = Draw(chrome!, inARow ? new Row { control } : control);

        var track = Sized(drawn, 52, 32);
        var handle = Sized(drawn, side, side);
        (handle.X + handle.Width / 2).Should().BeApproximately(track.X + centre, 0.5f);
        (handle.Y + handle.Height / 2).Should().BeApproximately(track.Y + 16, 0.5f);
    }

    /// <summary>An avatar's presence dot is anchored to its face, whatever the line that holds it does (#3103).</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnAvatarsPresenceDot_SitsAtItsFacesCorner(bool inARow)
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var avatar = new Avatar(name: "Ada", status: PresenceStatus.Online);
        var drawn = Draw(chrome!, inARow ? new Row { avatar } : avatar);

        var dot = drawn.Single(d => d.Fill == Css(M.Colors(Variant.Success).Base));
        var face = drawn.First(d => Paints(d) && Math.Abs(d.Width - d.Height) < 0.5f && d.Width > dot.Width);
        (dot.X + dot.Width).Should().BeApproximately(face.X + face.Width, 0.5f);
        (dot.Y + dot.Height).Should().BeApproximately(face.Y + face.Height, 0.5f);
    }

    [SkippableFact]
    public void AHoveredCheckbox_ShowsAStateLayerOf40AboutItsBox_AndMovesNothing()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var rest = Draw(chrome!, new Checkbox(false, () => { }, "Terms"));
        var hovered = Draw(chrome!, As(SimulatedState.Hovered, new Checkbox(false, () => { }, "Terms")));

        var box = Sized(hovered, 18, 18);
        (box.X, box.Y).Should().Be((Sized(rest, 18, 18).X, Sized(rest, 18, 18).Y));
        var layer = Sized(hovered, 40, 40);
        (layer.X, layer.Y).Should().Be((box.X - 11, box.Y - 11));
        layer.Fill.Should().NotBe("rgba(0, 0, 0, 0)");
        Sized(rest, 40, 40).Fill.Should().Be("rgba(0, 0, 0, 0)", "a layer at rest paints nothing");
    }

    [SkippableFact]
    public void ACheckboxInError_IsFilledWithTheErrorColourOnlyWhileChecked()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");
        var error = M.Colors(Variant.Destructive).Base;

        var checkedBox = Sized(Draw(chrome!, new Checkbox(true, () => { }) { Error = true }), 18, 18);
        var unchecked_ = Sized(Draw(chrome!, new Checkbox(false, () => { }) { Error = true }), 18, 18);

        checkedBox.Fill.Should().Be(Css(error));
        unchecked_.Fill.Should().Be("rgba(0, 0, 0, 0)");
        unchecked_.Outline.Should().Be(Css(error));
    }

    [SkippableFact]
    public void ADisabledCheckbox_UnderAPointer_ShowsNoStateLayer()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var drawn = Draw(chrome!, As(SimulatedState.Hovered, new Checkbox(true, () => { }) { Disabled = true }));

        drawn.Where(d => Is(d, 40, 40)).Should().OnlyContain(d => d.Fill == "rgba(0, 0, 0, 0)");
    }

    [SkippableFact]
    public void ARadio_RingsTheChosenOptionInPrimaryOverADotOf10_InRowsOf48()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var drawn = Draw(chrome!, new RadioGroup(["Card", "Cash"], 0, _ => { }));

        var rings = drawn.Where(d => Is(d, 20, 20) && Paints(d)).ToArray();
        rings.Select(ring => ring.Outline).Should().Equal(Css(M.Colors(Variant.Primary).Base), Css(M.TextSecondary));
        (rings[1].Y - rings[0].Y).Should().BeApproximately(48 + 4, 0.5f);
        var dot = drawn.Single(d => Is(d, 10, 10));
        (dot.X - rings[0].X, dot.Y - rings[0].Y).Should().Be((5f, 5f));
    }

    [SkippableFact]
    public void ADisabledSlider_DimsEachPart_AndNotTheGroup()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var drawn = Draw(chrome!, new Slider(0.5f, _ => { }) { Disabled = true });

        Sized(drawn, 4, 44).Fill.Should().Be(Css(M.TextPrimary, 0.38f));
        var stop = Sized(drawn, 4, 4);
        var tracks = drawn.Where(d => Math.Abs(d.Height - 16) < 0.5f && d.Fill != "rgba(0, 0, 0, 0)").OrderBy(d => d.X).ToArray();
        tracks.Should().HaveCount(2);
        (tracks[1].X + tracks[1].Width - (stop.X + stop.Width)).Should().BeApproximately(4, 0.5f);
    }
}
