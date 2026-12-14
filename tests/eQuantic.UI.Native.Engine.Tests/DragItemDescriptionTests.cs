using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// On Photon a drop zone's blocks say how to carry them (#1596), as a sortable item's controls say how to sort it: the
/// semantics walk describes every keyboard stop inside an enabled block of an enabled zone with the zone's instructions,
/// as the web appends them to the focused control's <c>aria-describedby</c> (<c>dom/drop-zone.ts</c>,
/// <c>describe</c>). The sortable half is <see cref="SortableItemDescriptionTests"/>.
/// </summary>
public class DragItemDescriptionTests
{
    private static readonly ZoneAnnouncements OwnWords = new("Use Enter.", "Took {0}.", "{0} at {1}.", "Not there.",
        "Left {0} at {1}.", "Back.");

    private static Pressable Block(string name) =>
        new(new Box(new BoxStyle { Width = 150, Height = 40 }), () => { }) { Label = name };

    /// <summary>A block outside every zone, then a zone holding a zone that is off with a block in it, then a block, a
    /// disabled block and a field; then a pressable and a block after the zone. The zone that is off comes first, so a
    /// block after it reads the zone around it again.</summary>
    private sealed class Page(ZoneAnnouncements? words) : StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var off = new Column(gap: 4);
            off.Add(new DragItem(Block("off"), "off"));

            var zone = new Column(gap: 8);
            zone.Add(new DropZone(off, "closed", _ => { }, words) { Enabled = false });
            zone.Add(new DragItem(Block("a"), "a"));
            zone.Add(new DragItem(Block("b"), "b") { Enabled = false });
            zone.Add(new DragItem(new TextEntry("", _ => { }) { Label = "Note" }, "note"));

            var page = new Column(gap: 8);
            page.Add(new DragItem(Block("loose"), "loose"));
            page.Add(new DropZone(zone, "week", _ => { }, words) { Label = "Week" });
            page.Add(Block("after"));
            page.Add(new DragItem(Block("late"), "late"));
            return page;
        }
    }

    private static Dictionary<string, SemanticNode> Read(ZoneAnnouncements? words)
    {
        var host = new PhotonHost(new Page(words), PhotonTheme.Instance, ThemeMode.Light, 400, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host.Semantics().Where(node => node.Label.Length > 0).GroupBy(node => node.Label)
            .ToDictionary(group => group.Key, group => group.First());
    }

    [Fact]
    public void ABlocksStop_SaysHowToCarryIt_InTheSdksWords()
    {
        Read(SdkStrings.Zones)["a"].Description.Should().Be(SdkStrings.Zones.Instructions);
        SdkStrings.Zones.Instructions.Should().Be(
            "Press Space to pick it up, the arrow keys to move it, and Enter to drop it.");
    }

    [Fact]
    public void ABlocksStop_SaysHowToCarryIt_InTheAppsOwnWords()
    {
        Read(OwnWords)["a"].Description.Should().Be("Use Enter.");
    }

    [Fact]
    public void NothingIsSaid_WhereNoKeyPicksABlockUp()
    {
        var nodes = Read(OwnWords);

        nodes["loose"].Description.Should().BeNull("a block outside every zone has nowhere to be carried");
        nodes["b"].Description.Should().BeNull("a disabled block is picked up by no key");
        nodes["Note"].Description.Should().BeNull("a field keeps its own keys, as the web leaves it alone");
        nodes["off"].Description.Should().BeNull("a zone that is off takes no carry, though the zone around it does");
        nodes["Week"].Description.Should().BeNull("the zone is a group a reader walks into, not a stop that carries");
        nodes["after"].Description.Should().BeNull("the zone's words end with it");
        nodes["late"].Description.Should().BeNull("a block after the zone is outside every zone");
        Read(null)["a"].Description.Should().BeNull("a zone with no words says nothing more");
    }
}
