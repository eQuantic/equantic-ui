using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A <see cref="Flexible"/> that keeps its content, in a browser (#814): the widths Photon gives it
/// (<c>AFlexibleThatKeepsItsContentOnPhotonTests</c>).
/// </summary>
public class AFlexibleThatKeepsItsContentInTheBrowserTests
{
    private static Box Wide(float width) => new(new BoxStyle { Width = width, Height = 40 });

    private static float[] Widths(string chrome, bool keepsContent)
    {
        var row = new Row(gap: 0) { Width = 300 };
        row.Add(new Flexible(Wide(200), 1, keepsContent: keepsContent));
        row.Add(new Flexible(Wide(40), 1, keepsContent: keepsContent));
        var page = new Column(gap: 0) { Cross = CrossAlign.Start, Width = 600 };
        page.Add(row);
        var sink = new StyleSink();
        var lowered = HtmlRenderer.RenderNode(WebRealizer.Lower(page, PhotonTheme.Instance, TypeScale.None, sink).Render());
        var html = "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(PhotonTheme.Instance) + sink.Css
            + "</style><body style=\"margin:0\">" + lowered
            + "<pre id=out></pre><script>const row=document.body.firstElementChild.firstElementChild;"
            + "document.getElementById('out').textContent='RESULT'+JSON.stringify("
            + "[...row.children].map(e=>e.getBoundingClientRect().width))+'END';</script>";
        return JsonSerializer.Deserialize<float[]>(HeadlessChrome.Reported(chrome, html))!;
    }

    [SkippableFact]
    public void AShareSmallerThanTheContent_IsItsContent()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        Widths(chrome!, true).Should().Equal(200, 100);
    }

    [SkippableFact]
    public void WithoutIt_TheShareIsTheShare()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        Widths(chrome!, false).Should().Equal(150, 150);
    }
}
