using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <see cref="Flexible"/> that keeps its content is never narrower than it (#814): the flex holds it at its content
/// and shares what is left among the others. The browser's twin is
/// <c>AFlexibleThatKeepsItsContentInTheBrowserTests</c>.
/// </summary>
public class AFlexibleThatKeepsItsContentOnPhotonTests
{
    private static Box Wide(float width) => new(new BoxStyle { Width = width, Height = 40 });

    private static float[] Widths(bool keepsContent)
    {
        var row = new Row(gap: 0) { Width = 300 };
        row.Add(new Flexible(Wide(200), 1, keepsContent: keepsContent));
        row.Add(new Flexible(Wide(40), 1, keepsContent: keepsContent));
        var page = new Column(gap: 0) { Cross = CrossAlign.Start, Width = SizeValue.Fill };
        page.Add(row);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 600, 300);
        try
        {
            var frame = host.RenderFrame(new DisplayListBuilder());
            return All(frame.Root).Where(node => node.Source is Flexible).Select(node => node.Bounds.Width).ToArray();
        }
        finally
        {
            host.Unmount();
        }
    }

    private static IEnumerable<LayoutNode> All(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var found in All(child))
                yield return found;
    }

    [Fact]
    public void AShareSmallerThanTheContent_IsItsContent() => Widths(true).Should().Equal(200, 100);

    [Fact]
    public void WithoutIt_TheShareIsTheShare() => Widths(false).Should().Equal(150, 150);
}
