using eQuantic.UI.Components;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// On Photon too, a button that states no size takes the theme's (#2570): under a slot that states Small, the button
/// measures as the small one does, and under <see cref="PhotonTheme"/> alone as the medium one, the component's own.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): a button that reads its default before the slot's ladder measures 40 high under a slot
/// that states Small, and fails.
/// </para>
/// </summary>
public class DefaultSizeOnPhotonTests
{
    private static (float Width, float Height) Measured(Button button, IAppTheme theme)
    {
        using var tester = new PhotonTester(theme, width: 480, height: 200);
        tester.Pump(new Row { button });
        var bounds = tester.Root.Children.Single().Bounds;
        return (bounds.Width, bounds.Height);
    }

    [Fact]
    public void AButtonThatStatesNoSize_MeasuresAsItsThemesDefault()
    {
        var small = PhotonTheme.Instance.With(button: new ButtonTheme { Controls = new ControlsTheme { DefaultSize = SizeVariant.Small } });

        Measured(new Button("Save"), small).Should().Be(Measured(new Button("Save", size: SizeVariant.Small), small))
            .And.NotBe(Measured(new Button("Save", size: SizeVariant.Medium), small));
        Measured(new Button("Save"), PhotonTheme.Instance)
            .Should().Be(Measured(new Button("Save", size: SizeVariant.Medium), PhotonTheme.Instance));
    }
}
