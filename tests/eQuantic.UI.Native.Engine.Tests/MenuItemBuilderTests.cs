using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A menu's item builder on Photon (#1612): the builder draws what an item shows, and the menu keeps the row,
/// its press and its role, and the item's label, which stays its accessible name. The content takes the item's
/// colour where it names none. The same for the menu a trigger opens and the one a request for the menu opens.
/// The web's half is in <c>MenuItemBuilderRealizerTests</c>.
/// </summary>
public class MenuItemBuilderTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly string[] Labels = ["Rename", "Delete"];
    private static readonly string[] Shown = ["Rename the report", "Delete it for good"];

    private static VisualNode Trigger() => new Box(new BoxStyle { Width = 120, Height = 40, Background = Theme.Surface });

    private static IEnumerable<(string Kind, Func<MenuItem[], VisualNode> Build, Action<PhotonHost> Open)> Menus()
    {
        yield return ("menu", items => new Menu(Trigger(), items, itemBuilder: index => new Text(Shown[index])),
            host => host.Tap(20, 20));
        yield return ("context menu", items => new ContextMenu(Trigger(), items, itemBuilder: index => new Text(Shown[index])),
            host => host.ContextRequest(20, 20));
    }

    private static PhotonHost Opened(VisualNode menu, Action<PhotonHost> open)
    {
        var host = new PhotonHost(menu, Theme, TestSettings.Light, 500, 500);
        host.RenderFrame(new DisplayListBuilder(), 0);
        open(host);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    [Fact]
    public void TheBuilderDrawsTheContent_AndTheLabelsStayTheItemsNames()
    {
        foreach (var (kind, build, open) in Menus())
        {
            var host = Opened(build([new MenuItem(Labels[0]), new MenuItem(Labels[1]) { Destructive = true }]), open);

            host.Semantics().Where(node => node.Role == SemanticRole.MenuItem).Select(node => node.Label)
                .Should().Equal(Labels, $"a {kind} item's label is its accessible name, whatever the builder draws");
            var drawn = host.LastFrame!.OverlayRoots.SelectMany(Walk)
                .Select(node => node.Source).OfType<Text>().Select(text => text.Content).ToList();
            drawn.Should().Contain(Shown, $"the builder draws what each {kind} item shows");
            drawn.Should().NotContain(Labels, "the labels are not drawn beside the builder's content");
        }
    }

    /// <summary>A text the builder gives no colour draws in the item's: the destructive one for a destructive
    /// item, where the default text colour would be the primary one.</summary>
    [Fact]
    public void TheBuildersText_TakesTheItemsColour()
    {
        var destructive = Theme.Colors(Variant.Destructive).Base;
        foreach (var (kind, build, open) in Menus())
        {
            foreach (var (isDestructive, colour, other) in new[]
                     {
                         (false, Theme.TextPrimary, destructive),
                         (true, destructive, Theme.TextPrimary),
                     })
            {
                var builder = new DisplayListBuilder();
                Opened(build([new MenuItem(Labels[0]) { Destructive = isDestructive }]), open).RenderFrame(builder, 32);
                var list = builder.Build();
                Paints(list, colour).Should().BeTrue(
                    $"a {kind} item's built text draws in its {(isDestructive ? "destructive" : "primary")} colour");
                Paints(list, other).Should().BeFalse("and in no other text colour");
            }
        }
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    /// <summary>With no platform text service, a text draws as bars in its ink at 30%
    /// (<c>AForegroundDescendsTests</c>).</summary>
    private static bool Paints(DisplayList list, ColorToken token)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);
        foreach (var command in list.Commands)
            if (command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == color) return true;
        return false;
    }
}
