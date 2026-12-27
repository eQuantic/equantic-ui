using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>A message holds no motion: a box's entries, and a state's, change none of its bytes (#2728, #3012).</summary>
public class TransitionInEmailTests
{
    private static string Html(BoxStyle style) => EmailRealizer.Lower(new Box(style), PhotonTheme.Instance);

    [Fact]
    public void ATransitionsEntries_AndAStatesMotion_ChangeNoByteOfAMessage()
    {
        var plain = new BoxStyle { Width = 100, Height = 40, Background = PhotonTheme.Instance.TextPrimary };
        var moving = plain with
        {
            Transition = TransitionSpec.All().And(TransitionSpec.Colors(15)).And(TransitionSpec.Snap(StyleChannels.Opacity)),
            Hover = new StyleDiff { Opacity = 0.5f, Transition = TransitionSpec.Colors(45) },
        };

        Html(moving).Should().Be(Html(plain));
    }
}
