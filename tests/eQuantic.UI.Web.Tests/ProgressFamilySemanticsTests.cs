using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the progress family SAYS (#2999): every role, ARIA attribute and tab stop its markup carries, and every stop a
/// screen reader meets. A look is the theme's to state and none of it is said, so a bar with a remaining track and a
/// stop, a refresh on a surface and a skeleton with another glint announce exactly what they did. The Photon half is
/// <c>ProgressFamilySemanticsTests</c> of the engine's tests.
/// </summary>
public class ProgressFamilySemanticsTests
{
    private static IAppTheme Theme(string name) => name == "material" ? MaterialTheme.Instance : PhotonTheme.Instance;

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    /// <summary>Each node's role, ARIA attributes and tab stop, in document order, one line per node that has any. A node
    /// with nothing in it that is only hidden from a reader says what no node says, and is left out: it is how a bar's
    /// empty counterweight is written, which an anatomy may draw as a box instead.</summary>
    private static string[] Markup(VisualNode node, string theme) =>
        Walk(WebRealizer.Lower(node, Theme(theme)).Render())
            .Where(element => element.Children.Count > 0 || element.Attributes.Keys.Any(key =>
                key is "role" or "tabindex" || (key.StartsWith("aria-", StringComparison.Ordinal) && key != "aria-hidden")))
            .Select(element => string.Join(" ", element.Attributes
                .Where(a => a.Key is "role" or "tabindex" || a.Key.StartsWith("aria-", StringComparison.Ordinal))
                .OrderBy(a => a.Key, StringComparer.Ordinal)
                .Select(a => $"{a.Key}={a.Value}")))
            .Where(line => line.Length > 0)
            .ToArray();

    private static Announcement[] Heard(VisualNode node, string theme)
    {
        using var tester = new ComponentTester(Theme(theme));
        tester.Pump(node);
        return tester.Semantics.ToArray();
    }

    [Theory]
    [InlineData("photon")]
    [InlineData("material")]
    public void ADeterminateBarSaysItsRoleNameValueAndRange(string theme)
    {
        var bar = new ProgressBar(0.45f) { Label = "Uploading", ValueText = "3 of 7 files" };

        Markup(bar, theme).Should().Equal(
            "aria-label=Uploading aria-valuemax=1 aria-valuemin=0 aria-valuenow=0.45 aria-valuetext=3 of 7 files role=progressbar");
        Heard(bar, theme).Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Role = SemanticRole.ProgressIndicator, Name = "Uploading", Value = "3 of 7 files" });
    }

    [Theory]
    [InlineData("photon")]
    [InlineData("material")]
    public void AnEmptyAndAFullBarSayTheSame(string theme)
    {
        Markup(new ProgressBar(0f) { Label = "Uploading" }, theme).Should().Equal(
            "aria-label=Uploading aria-valuemax=1 aria-valuemin=0 aria-valuenow=0 role=progressbar");
        Markup(new ProgressBar(1f) { Label = "Uploading" }, theme).Should().Equal(
            "aria-label=Uploading aria-valuemax=1 aria-valuemin=0 aria-valuenow=1 role=progressbar");
    }

    [Theory]
    [InlineData("photon")]
    [InlineData("material")]
    public void AnIndeterminateBarSaysItsRoleAndNameAlone(string theme)
    {
        var bar = new ProgressBar { Label = "Syncing" };

        Markup(bar, theme).Should().Equal("aria-label=Syncing role=progressbar");
        var heard = Heard(bar, theme).Should().ContainSingle().Which;
        heard.Role.Should().Be(SemanticRole.ProgressIndicator);
        heard.Name.Should().Be("Syncing");
        heard.Value.Should().BeNull();
    }

    [Theory]
    [InlineData("photon", false)]
    [InlineData("photon", true)]
    [InlineData("material", false)]
    [InlineData("material", true)]
    public void APullToRefreshSaysItsContentAlone(string theme, bool refreshing)
    {
        var refresh = new PullToRefresh(new Text("Inbox"), () => { }) { Refreshing = refreshing };

        // The indicator is a picture of a gesture: hidden from a reader, with no role, name or live region.
        Markup(refresh, theme).Should().Equal("aria-hidden=true");
        Heard(refresh, theme).Should().BeEquivalentTo(Heard(new Text("Inbox"), theme));
    }

    [Theory]
    [InlineData("photon", SkeletonShape.Line)]
    [InlineData("photon", SkeletonShape.Circle)]
    [InlineData("photon", SkeletonShape.Block)]
    [InlineData("material", SkeletonShape.Block)]
    public void ASkeletonSaysNothing(string theme, SkeletonShape shape)
    {
        var skeleton = new Skeleton(shape, 120, 40);

        Markup(skeleton, theme).Should().BeEmpty();
        Heard(skeleton, theme).Should().BeEmpty();
    }
}
