using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>
/// A part a screen keeps while it says the same reaches a message as what its builder answers (#2288): a message is
/// drawn once, with nothing kept before it, so its HTML and its text hold the part and neither refuses it.
/// </summary>
public class MemoEmailTests
{
    [Fact]
    public void BothAlternatives_CarryWhatTheBuilderAnswers()
    {
        var total = 12;
        var message = EmailRenderer.Render(new Memo(total, () => new Text($"total {total}", TypeRole.BodyM)), PhotonTheme.Instance);

        message.Html.Should().Contain("total 12", "the HTML is what the builder answers");
        message.PlainText.Should().Contain("total 12", "and so is the text");
    }
}
