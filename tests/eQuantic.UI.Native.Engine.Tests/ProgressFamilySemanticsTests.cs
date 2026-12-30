using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the progress family hands a native bridge (#2999): the role, the name, the value, the range and the live region
/// of every stop, and no stop beyond them, under Photon's theme and under Material's, whatever either draws. The web half
/// is <c>ProgressFamilySemanticsTests</c> of the web tests.
/// </summary>
public class ProgressFamilySemanticsTests
{
    private static IAppTheme Theme(string name) => name == "material" ? MaterialTheme.Instance : PhotonTheme.Instance;

    private static string[] Said(VisualNode node, string theme)
    {
        var host = new PhotonHost(node, Theme(theme), TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        return host.Semantics()
            .Select(s => FormattableString.Invariant(
                $"{s.Role}|{s.Label}|{s.Value}|{(s.Range is { } r ? FormattableString.Invariant($"{r.Now:0.###} of {r.Min:0.###}..{r.Max:0.###}") : "")}|{s.Live}"))
            .ToArray();
    }

    [Theory]
    [InlineData("photon")]
    [InlineData("material")]
    public void ADeterminateBarSaysItsRoleNameValueAndRange(string theme) =>
        Said(new ProgressBar(0.45f) { Label = "Uploading", ValueText = "3 of 7 files" }, theme)
            .Should().Equal("ProgressIndicator|Uploading|3 of 7 files|0.45 of 0..1|");

    [Theory]
    [InlineData("photon")]
    [InlineData("material")]
    public void AnIndeterminateBarSaysItsRoleAndNameAlone(string theme) =>
        Said(new ProgressBar { Label = "Syncing" }, theme).Should().Equal("ProgressIndicator|Syncing|||");

    [Theory]
    [InlineData("photon", false)]
    [InlineData("photon", true)]
    [InlineData("material", false)]
    [InlineData("material", true)]
    public void APullToRefreshSaysItsContentAlone(string theme, bool refreshing) =>
        Said(new PullToRefresh(new Text("Inbox"), () => { }) { Refreshing = refreshing }, theme)
            .Should().Equal(Said(new Text("Inbox"), theme));

    [Theory]
    [InlineData("photon", SkeletonShape.Line)]
    [InlineData("photon", SkeletonShape.Circle)]
    [InlineData("photon", SkeletonShape.Block)]
    [InlineData("material", SkeletonShape.Block)]
    public void ASkeletonSaysNothing(string theme, SkeletonShape shape) =>
        Said(new Skeleton(shape, 120, 40), theme).Should().BeEmpty();
}
