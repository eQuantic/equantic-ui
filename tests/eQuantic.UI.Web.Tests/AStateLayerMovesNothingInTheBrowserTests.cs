using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A state layer takes no room (#2998, task 1.2), measured in Chrome: a box of 40 positioned at -11 about a mark of 18,
/// in the mark's own stack after it, leaves the row, the stack, the mark and the label where they stand without it, and
/// covers the mark. Photon's half is <c>AStateLayerMovesNothingTests</c>.
/// </summary>
public class AStateLayerMovesNothingInTheBrowserTests
{
    private static VisualNode Row(bool layered)
    {
        var mark = new Box(new BoxStyle { Width = 18, Height = 18, Background = PhotonTheme.Instance.Surface });
        var stack = new Stack();
        stack.Add(mark);
        if (layered)
            stack.Add(new Positioned(
                new Box(new BoxStyle { Width = 40, Height = 40, Background = PhotonTheme.Instance.SurfaceSubtle }),
                top: -11, start: -11));
        var row = new Row(gap: 12) { Cross = CrossAlign.Center };
        row.Add(stack);
        row.Add(new Text("Label", TypeRole.BodyM));
        var page = new Column(gap: 0) { Padding = EdgeInsets.All(40) };
        page.Add(row);
        return page;
    }

    private static string Page(VisualNode node)
    {
        var sink = new StyleSink();
        var lowered = HtmlRenderer.RenderNode(WebRealizer.Lower(node, PhotonTheme.Instance, TypeScale.None, sink).Render());
        return "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(PhotonTheme.Instance) + sink.Css
            + "</style><body style=\"margin:0\">" + lowered
            + "<pre id=out></pre><script>const all=[...document.body.querySelectorAll('*')];"
            + "const rect=e=>{const r=e.getBoundingClientRect();return [r.x,r.y,r.width,r.height]};"
            + "const label=all.find(e=>e.children.length==0&&e.textContent=='Label');"
            + "const sized=s=>all.find(e=>{const r=e.getBoundingClientRect();return r.width==s&&r.height==s});"
            + "const mark=sized(18),layer=sized(40),m=mark.getBoundingClientRect(),row=label.parentElement;"
            + "document.getElementById('out').textContent='RESULT'+JSON.stringify({row:rect(row),stack:rect(row.firstElementChild),"
            + "label:rect(label),mark:rect(mark),layer:layer?rect(layer):null,"
            + "onTop:document.elementFromPoint(m.x+m.width/2,m.y+m.height/2)===mark})+'END';</script>";
    }

    [SkippableFact]
    public void TheRowTheStackTheMarkAndTheLabelStandWhereTheyStood()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        using var plain = JsonDocument.Parse(HeadlessChrome.Reported(chrome!, Page(Row(layered: false))));
        using var layered = JsonDocument.Parse(HeadlessChrome.Reported(chrome!, Page(Row(layered: true))));
        float[] At(JsonDocument report, string name) =>
            report.RootElement.GetProperty(name).EnumerateArray().Select(v => v.GetSingle()).ToArray();

        foreach (var part in new[] { "row", "stack", "label", "mark" })
            At(layered, part).Should().Equal(At(plain, part), $"the {part} does not move for a state layer");
        var mark = At(layered, "mark");
        At(layered, "layer").Should().Equal([mark[0] - 11, mark[1] - 11, 40, 40], "the layer is centred on the mark");
        layered.RootElement.GetProperty("onTop").GetBoolean().Should().BeFalse("the layer, declared after the mark, covers it");
    }
}
