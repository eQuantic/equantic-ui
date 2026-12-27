using System.Text;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// PHOTON'S EXTRA SMALL, DRAWN ON BOTH TARGETS (#2570, task 8.3): the button, the icon button, the segmented control, the
/// stepper and the avatar, comfortable and compact, the web's markup and rules as a text golden and Photon's reference
/// backend as a PNG, and beside them the rung's height in each density (24 under a pointer's density, 20 compact) and the
/// avatar's 20.
/// </summary>
public class ExtraSmallGoldenTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private const float Width = 200;
    private const float Height = 200;

    private static VisualNode Page()
    {
        // The segmented control takes no size of its own: a style states the control ladder's default for it.
        var extraSmall = new SegmentedTheme { Controls = new ControlsTheme { DefaultSize = SizeVariant.XSmall } };
        var column = new Column(gap: 8) { Padding = EdgeInsets.All(8), Width = SizeValue.Fill, Cross = CrossAlign.Start };
        column.Add(new Button("Save", size: SizeVariant.XSmall));
        column.Add(new IconButton(new Icon(Icons.Check), "Done", size: SizeVariant.XSmall));
        column.Add(new SegmentedControl(["Day", "Week"], 0, style: extraSmall) { Stretch = false });
        column.Add(new Stepper(3, size: SizeVariant.XSmall));
        column.Add(new Avatar(size: SizeVariant.XSmall, name: "Ana Lima"));
        return column;
    }

    [Theory]
    [InlineData(Density.Comfortable, 24)]
    [InlineData(Density.Compact, 20)]
    public void TheExtraSmallControls_AreDrawnAtTheRung(Density density, float rung)
    {
        var name = $"extra-small-{density.ToString().ToLowerInvariant()}";

        using var photon = new PhotonTester(Theme, width: Width, height: Height, density: density);
        photon.Pump(Page());
        GoldenImage.Match((int)Width, (int)Height, photon.ReadPixelsSrgb(), name);

        using var web = new ComponentTester(Theme, width: Width, density: density);
        web.Pump(Page());
        var text = new StringBuilder("### web\n");
        text.Append(web.Html.Replace("><", ">\n<", StringComparison.Ordinal)).Append("\n### css\n");
        text.Append(web.Css.Replace("}", "}\n", StringComparison.Ordinal));
        if (text[^1] != '\n') text.Append('\n');
        GoldenImage.MatchText(text.ToString(), name + "-web");

        photon.Root.Children.Select(child => child.Bounds.Height).Should()
            .Equal([rung, rung, rung, rung, 20], "the button, the icon button, the segmented control, the stepper, the avatar");
    }
}
