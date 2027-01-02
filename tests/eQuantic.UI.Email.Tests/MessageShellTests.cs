using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>What the document around the tree says and keeps (#3442): its title, its padding, and the width every engine reads.</summary>
public class MessageShellTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static string Html(string? title = null, EdgeInsets? padding = null) =>
        EmailRenderer.Render(new Text("Hello"), Theme, title: title, padding: padding).Html;

    [Fact]
    public void AMessageNamesItself()
    {
        Html("Ana & Rui <invited> you").Should().Contain("<title>Ana &amp; Rui &lt;invited&gt; you</title>");
        Html().Should().Contain("<title></title>");
    }

    [Fact]
    public void TheSheetKeepsThePaddingItIsGiven()
    {
        Html().Should().Contain("<tr><td style=\"padding: 24px; ");
        Html(padding: EdgeInsets.Zero).Should().Contain("<tr><td style=\"padding: 0px; ").And.NotContain("padding: 24px;");
        Html(padding: new EdgeInsets(Space.S4, 10, Space.S2, 0)).Should()
            .Contain($"<tr><td style=\"padding: 10px {Theme.Spacing.Resolve(Space.S2)}px 0px {Theme.Spacing.Resolve(Space.S4)}px; ");
    }

    /// <summary>
    /// Word's engine, Outlook on Windows, reads neither <c>max-width</c> nor <c>table-layout</c>, so the sheet states its 600 in
    /// pixels, in the attribute and in the style: a sheet of <c>100%</c> capped at 600 fits a phone as well and is as
    /// wide as the window there. What a browser makes of the same markup is <see cref="MessageInTheBrowserTests"/>.
    /// </summary>
    [Fact]
    public void TheSheetStatesItsWidthToAnEngineThatReadsNoCap() =>
        Html().Should().Contain("width=\"600\" style=\"border-collapse: collapse; width: 600px; max-width: 100%;");
}
