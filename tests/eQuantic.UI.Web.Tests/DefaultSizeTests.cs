using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A control that states no size takes the theme's (#2570): the nearer of the instance's style, the theme's family slot and
/// its control ladder, and the component's own default where no theme states one.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): a button that reads its size before the slot's ladder draws Medium under a slot that states
/// Small, and fails the second case.
/// </para>
/// </summary>
public class DefaultSizeTests
{
    private static string Css(VisualNode control, IAppTheme theme)
    {
        using var tester = new ComponentTester(theme);
        tester.Pump(control);
        return tester.Css;
    }

    private static IAppTheme ButtonDefault(SizeVariant size) =>
        PhotonTheme.Instance.With(button: new ButtonTheme { Controls = new ControlsTheme { DefaultSize = size } });

    [Fact]
    public void ControlsThatStateNoSize_AreDrawnAtTheirOwnDefault_UnderPhoton()
    {
        Css(new Button("Save"), PhotonTheme.Instance).Should().Be(Css(new Button("Save", size: SizeVariant.Medium), PhotonTheme.Instance));
        Css(new IconButton(new Icon(Icons.Check), "Done"), PhotonTheme.Instance)
            .Should().Be(Css(new IconButton(new Icon(Icons.Check), "Done", size: SizeVariant.Medium), PhotonTheme.Instance));
        Css(new TextInput("a"), PhotonTheme.Instance).Should().Be(Css(new TextInput("a", size: SizeVariant.Large), PhotonTheme.Instance));
        Css(new Stepper(1), PhotonTheme.Instance).Should().Be(Css(new Stepper(1, size: SizeVariant.Medium), PhotonTheme.Instance));
    }

    [Fact]
    public void AButtonThatStatesNoSize_TakesItsSlotsDefault_AndOneThatStatesItsOwnKeepsIt()
    {
        var theme = ButtonDefault(SizeVariant.Small);

        Css(new Button("Save"), theme).Should().Be(Css(new Button("Save", size: SizeVariant.Small), theme))
            .And.NotBe(Css(new Button("Save", size: SizeVariant.Medium), theme));
        Css(new Button("Save", size: SizeVariant.Large), theme).Should().Be(Css(new Button("Save", size: SizeVariant.Large), PhotonTheme.Instance));
    }

    [Fact]
    public void TheInstancesStyle_IsNearerThanTheSlot()
    {
        var style = new ButtonTheme { Controls = new ControlsTheme { DefaultSize = SizeVariant.XLarge } };
        var theme = ButtonDefault(SizeVariant.Small);

        Css(new Button("Save", style: style), theme).Should().Be(Css(new Button("Save", size: SizeVariant.XLarge, style: style), theme));
    }

    [Fact]
    public void AFieldUnderAThemeThatDefaultsToASizeItHasNot_IsDrawnAtItsSmallest()
    {
        var theme = PhotonTheme.Instance.With(input: new InputTheme { Controls = new ControlsTheme { DefaultSize = SizeVariant.Small } });

        Css(new TextInput("a"), theme).Should().Be(Css(new TextInput("a", size: SizeVariant.Medium), theme));
    }
}
