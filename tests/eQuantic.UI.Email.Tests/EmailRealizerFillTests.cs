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

    /// <summary>A line between two points along one axis is stated whole, as the web states it: written with the stops
    /// where the line put them, the gradient was spread over the whole cell.</summary>
    [Theory]
    [InlineData(0.25f, 0.5f, 0.75f, 0.5f, "to right, #ff0000 25%, #0000ff 75%")]
    [InlineData(0.75f, 0.5f, 0.5f, 0.5f, "to left, #ff0000 25%, #0000ff 50%")]
    [InlineData(0.5f, 0, 0.5f, 0.5f, "to bottom, #ff0000 0%, #0000ff 50%")]
    [InlineData(0.5f, 0.75f, 0.5f, 0, "to top, #ff0000 25%, #0000ff 100%")]
    [InlineData(0, 0, 1, 1, "to bottom right, #ff0000 0%, #0000ff 100%")]
    public void ALineBetweenTwoPoints_IsStatedWhereItRunsAlongOneAxis(float x, float y, float endX, float endY, string written) =>
        Cell(Brush.Linear(GradientLine.Between(new Point(x, y), new Point(endX, endY)), Red, Blue)).Should()
            .Contain($"background-image: linear-gradient({written})");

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
