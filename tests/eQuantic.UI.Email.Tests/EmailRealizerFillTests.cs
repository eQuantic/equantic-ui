using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>What a box's brush writes on a message's cell (#2528): a colour, and over it a gradient's function.</summary>
public class EmailRealizerFillTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly ColorToken Red = new(Color.FromRgb(0xff, 0x00, 0x00));
    private static readonly ColorToken Blue = new(Color.FromRgb(0x00, 0x00, 0xff));
    private static readonly ColorToken Green = new(Color.FromRgb(0x00, 0xff, 0x00));
    private static readonly ColorToken Base = new(Color.FromRgb(0x11, 0x22, 0x33));

    private static string Cell(Brush fill) =>
        EmailRealizer.Lower(new Box(new BoxStyle { Background = fill }), Theme);

    [Fact]
    public void AGradientIsItsMeanColour_AndOverItTheFunction() =>
        Cell(Brush.Linear(GradientDirection.ToRight, Red, Blue)).Should()
            .Contain("background-color: #800080")
            .And.Contain("background-image: linear-gradient(to right, #ff0000 0%, #0000ff 100%)");

    [Fact]
    public void ALayeredFill_WritesItsLowestColour_AndItsTopmostGradient() =>
        Cell(Brush.Layered(
                new SolidBrush(Base),
                Brush.Linear(GradientDirection.ToRight, Red, Blue),
                Brush.Linear(GradientDirection.ToBottom, Green, Blue)))
            .Should()
            .Contain("background-color: #112233")
            .And.Contain("background-image: linear-gradient(to bottom, #00ff00 0%, #0000ff 100%)")
            .And.NotContain("#ff0000");
}
