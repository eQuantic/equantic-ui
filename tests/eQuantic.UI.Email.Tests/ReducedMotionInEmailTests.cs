using System.Text;
using eQuantic.UI.Email;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>
/// A message does not move, so its components read no request for less motion (#499), and the context the email
/// walk makes for a subtree in another theme answers what the context it stands in answers, as every realizer's
/// subtree context does.
/// </summary>
public class ReducedMotionInEmailTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>Writes what its context answers for less motion, under its name.</summary>
    private sealed class MotionReader(string name) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text($"{name} motion={context.ReducedMotion}", TypeRole.BodyM);
    }

    [Fact]
    public void AMessage_AsksForNoLessMotion()
    {
        var message = EmailRenderer.Render(new Column { new MotionReader("root"), new Theme(new PhotonTheme(), new MotionReader("themed")) }, Theme);

        message.Html.Should().Contain("root motion=False").And.Contain("themed motion=False");
    }

    [Fact]
    public void ASubtreeInAnotherTheme_AnswersWhatItsWalkAnswers()
    {
        var html = new StringBuilder();
        new Theme(new PhotonTheme(), new MotionReader("themed"))
            .Accept(new EmailVisitor(new ComponentContext(Theme, reducedMotion: true), html), default);

        html.ToString().Should().Contain("themed motion=True");
    }
}
