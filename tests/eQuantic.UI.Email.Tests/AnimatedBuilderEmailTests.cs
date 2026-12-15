using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>
/// A value that moves reaches a message as the child built for the value it appears at (#1559): a message is drawn
/// once, as the server draws a page's first frame, so its HTML and its text are the builder's answer for <c>from</c>,
/// or for <c>value</c> when there is no <c>from</c>, and never a refusal.
/// </summary>
public class AnimatedBuilderEmailTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    [Theory]
    [InlineData(0.25, 0.5, "value 0.25")]
    [InlineData(null, 0.5, "value 0.5")]
    public void BothAlternatives_CarryTheChildBuiltForTheArrivalValue(double? from, double value, string expected)
    {
        var node = new AnimatedBuilder(value, shown => new Text("value " + shown.ToString(System.Globalization.CultureInfo.InvariantCulture), TypeRole.BodyM), from: from);

        var message = EmailRenderer.Render(node, Theme);

        message.Html.Should().Contain(expected, "the HTML is the child the builder answered for the arrival value");
        message.PlainText.Should().Contain(expected, "and so is the text");
    }
}
