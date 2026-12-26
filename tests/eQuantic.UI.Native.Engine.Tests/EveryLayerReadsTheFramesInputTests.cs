using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the host says of a frame's input is one thing for the page and every layer over it (#3021): the control that is
/// pressed, hovered or focused is drawn so in whichever layer holds it, and nothing of it shows in the others.
/// </summary>
public class EveryLayerReadsTheFramesInputTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly string[] Places = ["page", "first layer", "second layer"];

    private static ColorToken Of(int place, byte state) => new(Color.FromRgb((byte)(0x20 * (place + 1)), state, 0x60));

    /// <summary>A button of its own colours for each state, <paramref name="place"/> rows down.</summary>
    private static Box Button(int place) => new(new BoxStyle { Padding = new EdgeInsets(0, place * 60f, 0, 0) },
        new Pressable(new Box(new BoxStyle
        {
            Width = 200,
            Height = 48,
            Background = Theme.Surface,
            Pressed = new StyleDiff { Background = Of(place, 0x11) },
            Hover = new StyleDiff { Background = Of(place, 0x22) },
            Focus = new StyleDiff { Background = Of(place, 0x33) },
        }), () => { }) { Label = Places[place] });

    private static PhotonHost Open()
    {
        var page = new Stack();
        page.Add(Button(0));
        page.Add(new Overlay(Button(1), modal: false));
        page.Add(new Overlay(Button(2), modal: false));
        var host = new PhotonHost(page, Theme, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static List<string> Painted(PhotonHost host, byte state)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var fills = new HashSet<Color>();
        foreach (var command in builder.Build().Commands)
            if (command.Kind == DrawCommandKind.FillRRect) fills.Add(command.Paint.Color);
        return Places.Where((_, place) => fills.Contains(Of(place, state).Resolve(ThemeMode.Light, ContrastLevel.Standard))).ToList();
    }

    [Theory]
    [InlineData("page")]
    [InlineData("first layer")]
    [InlineData("second layer")]
    public void TheControlTheInputIsOn_IsDrawnSo_AndNoOther(string where)
    {
        var host = Open();
        var at = host.LastFrame!.HitRegions.Single(region => region.Node.Label == where).Bounds.Center;

        host.PointerMove(at.X, at.Y);
        Painted(host, 0x22).Should().Equal([where], "the pointer is over that button alone");

        host.PressDown(at.X, at.Y);
        Painted(host, 0x11).Should().Equal([where], "that button alone is held");
        host.PressUp(at.X, at.Y);

        host.PointerMove(390, 290);
        // The press left the focus on that button: once around the three stops, Tab shows it there.
        foreach (var _ in Places) host.FocusNext();
        Painted(host, 0x33).Should().Equal([where], "the focus is on that button alone");
    }
}
