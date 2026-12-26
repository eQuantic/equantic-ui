using System.Text.Json;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Material 3's switch and checkbox as a browser draws them (#2998), each state through <see cref="Simulated"/>: the
/// same numbers <c>MaterialSelectionControlsTests</c> reads from Photon's display list.
/// </summary>
public class MaterialSelectionControlsInTheBrowserTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;

    private sealed record Drawn(float X, float Y, float Width, float Height, string Fill);

    private static Drawn[] Draw(string chrome, VisualNode control)
    {
        var page = new Column(gap: 0) { Padding = EdgeInsets.All(40), Width = 300 };
        page.Add(control);
        var sink = new StyleSink();
        var lowered = HtmlRenderer.RenderNode(WebRealizer.Lower(page, M, TypeScale.None, sink).Render());
        var html = "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(M) + sink.Css
            + "</style><style>*{transition:none!important}</style><body style=\"margin:0\">" + lowered
            + "<pre id=out></pre><script>document.getElementById('out').textContent='RESULT'+JSON.stringify("
            + "[...document.body.querySelectorAll('*:not(pre):not(script)')].map(e=>{const r=e.getBoundingClientRect();"
            + "return {X:r.x,Y:r.y,Width:r.width,Height:r.height,Fill:getComputedStyle(e).backgroundColor}}))+'END';</script>";
        return JsonSerializer.Deserialize<Drawn[]>(HeadlessChrome.Reported(chrome, html))!;
    }

    private static Drawn Sized(Drawn[] drawn, float width, float height) => drawn.First(d =>
        Math.Abs(d.Width - width) < 0.5f && Math.Abs(d.Height - height) < 0.5f);

    private static VisualNode As(SimulatedState state, VisualNode control) =>
        state == SimulatedState.None ? control : new Simulated(state, control);

    [SkippableTheory]
    [InlineData(false, SimulatedState.None, 16, 16)]
    [InlineData(true, SimulatedState.None, 24, 36)]
    [InlineData(false, SimulatedState.Pressed, 28, 16)]
    [InlineData(true, SimulatedState.Pressed, 28, 36)]
    public void ASwitchsHandle_HasItsStatesSizeAboutOneCentre(bool on, SimulatedState state, float side, float centre)
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var drawn = Draw(chrome!, As(state, new Switch(on, () => { })));

        var track = Sized(drawn, 52, 32);
        var handle = Sized(drawn, side, side);
        (handle.X + handle.Width / 2).Should().BeApproximately(track.X + centre, 0.5f);
        (handle.Y + handle.Height / 2).Should().BeApproximately(track.Y + 16, 0.5f);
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
}
