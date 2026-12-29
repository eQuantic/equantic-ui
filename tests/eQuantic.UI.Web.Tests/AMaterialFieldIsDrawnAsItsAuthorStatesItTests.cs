using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the web writes for Material's fields that one frame cannot show (#815): the minimum width of
/// <c>TextFieldDefaults.MinWidth</c>, and the motions Material Web states for them (<c>field.ts</c>'s label over 150ms,
/// <c>_content.scss</c>'s placeholder in after 67ms over 83ms and out at once), since the vocabulary states no spring.
/// The colours, the lines and the places are read from a Photon frame and from a browser.
/// </summary>
public class AMaterialFieldIsDrawnAsItsAuthorStatesItTests
{
    private static string Css(VisualNode node, IAppTheme theme)
    {
        var sink = new StyleSink();
        var html = WebRealizer.Lower(node, theme, TypeScale.None, sink, Density.Comfortable).Render();
        return sink.Css + html;
    }

    private static VisualNode Field() => new TextInput("", _ => { }, title: "Name", placeholder: "Ada", prefix: "$");

    [Fact]
    public void AMaterialFieldIsAtLeastTwoHundredAndEighty_AndNoOtherThemesIs()
    {
        Css(Field(), MaterialTheme.Instance).Should().Contain("min-width:280px");
        Css(Field(), PhotonTheme.Instance).Should().NotContain("min-width:280px");
    }

    [Fact]
    public void ALookThatStatesAMinimumWidth_DrawsIt()
    {
        var button = new ButtonTheme { Container = new VariantStyles { All = new PartStyle { MinWidth = 123 } } };

        Css(new Components.Button("Go", onPressed: () => { }), PhotonTheme.Instance.With(button: button))
            .Should().Contain("min-width:123px");
    }

    [Fact]
    public void TheLabelAndTheContentMoveAsMaterialWebStates()
    {
        var css = Css(Field(), MaterialTheme.Instance);
        static string Time(int ms) => $"calc({ms}ms * var(--eq-motion, 1))";
        var standard = "cubic-bezier(0.2, 0, 0, 1)";

        css.Should().Contain($"{Time(150)} {standard}", "the label travels and takes its colour over 150ms");
        css.Should().Contain($"{Time(83)} {standard} {Time(67)}", "the placeholder comes in once the label is away");
        css.Should().MatchRegex(Regex.Escape($"{Time(83)} {standard}") + "[;,}]", "and leaves at once");
    }
}
