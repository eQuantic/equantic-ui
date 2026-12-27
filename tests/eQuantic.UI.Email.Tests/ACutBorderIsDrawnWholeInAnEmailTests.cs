using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>A mail client has no way to place a border's gap, so an email draws a cut-out box's border whole and its
/// marked child as itself (#3011).</summary>
public class ACutBorderIsDrawnWholeInAnEmailTests
{
    [Fact]
    public void TheBorder_IsWhole_AndTheChildIsThere()
    {
        var box = new Box(new BoxStyle { Border = new Border(1, new ColorToken(Color.Black)) { Cutout = true } },
            new BorderCutout(new Text("Email"), padding: 4));

        EmailRealizer.Lower(box, PhotonTheme.Instance).Should().Contain("border: 1px solid #000000").And.Contain("Email");
    }
}
