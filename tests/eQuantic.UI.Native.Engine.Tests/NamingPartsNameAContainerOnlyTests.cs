using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A part that <see cref="LabelPart.NamesContainer"/> names the container around it and no control beside it, on every
/// target: the web's lowering here and Photon's semantics here, with the browser's lowering in
/// <c>naming-parts.spec.ts</c>. A dialog's title is such a part, so a field in the same column, labelled or not, never
/// takes the title and never makes two fields a refusal. The same part without the flag names the entry, as it always has.
/// </summary>
public class NamingPartsNameAContainerOnlyTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static VisualNode Dialog(bool namesContainer, int entries)
    {
        var column = new Column(gap: 8);
        column.Add(new LabelPart(new Text("Rename file", TypeRole.Label)) { NamesContainer = namesContainer });
        for (var i = 0; i < entries; i++) column.Add(new TextEntry("", _ => { }));
        return new Overlay(column) { Modal = true, Open = true };
    }

    private static (string? Dialog, string?[] Entries) Web(VisualNode tree)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return (NullIfEmpty(tester.Semantics.Single(stop => stop.Role == SemanticRole.Dialog).Name),
            [.. tester.Semantics.Where(stop => stop.Role == SemanticRole.TextField).Select(stop => NullIfEmpty(stop.Name))]);
    }

    private static (string? Dialog, string?[] Entries) Photon(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, ThemeMode.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var stops = host.Semantics();
        return (NullIfEmpty(stops.Single(stop => stop.Role == SemanticRole.Dialog).Label),
            [.. stops.Where(stop => stop.Role == SemanticRole.TextField).Select(stop => NullIfEmpty(stop.Label))]);
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    [Fact]
    public void TheWeb_ANamesContainerPartNamesTheOverlay_AndAnUnlabelledEntryTakesNothing()
    {
        var (dialog, entries) = Web(Dialog(namesContainer: true, entries: 1));
        dialog.Should().Be("Rename file");
        entries.Should().Equal([null]);
    }

    [Fact]
    public void Photon_ANamesContainerPartNamesTheOverlay_AndAnUnlabelledEntryTakesNothing()
    {
        var (dialog, entries) = Photon(Dialog(namesContainer: true, entries: 1));
        dialog.Should().Be("Rename file");
        entries.Should().Equal([null]);
    }

    [Fact]
    public void TheWeb_ANamesContainerPartBesideTwoUnlabelledEntries_NamesTheOverlay_AndRefusesNothing()
    {
        var (dialog, entries) = Web(Dialog(namesContainer: true, entries: 2));
        dialog.Should().Be("Rename file");
        entries.Should().Equal([null, null]);
    }

    [Fact]
    public void Photon_ANamesContainerPartBesideTwoUnlabelledEntries_NamesTheOverlay_AndRefusesNothing()
    {
        var (dialog, entries) = Photon(Dialog(namesContainer: true, entries: 2));
        dialog.Should().Be("Rename file");
        entries.Should().Equal([null, null]);
    }

    [Fact]
    public void TheWeb_TheSamePartWithoutTheFlag_NamesTheEntry_AsItAlwaysDid()
    {
        var (dialog, entries) = Web(Dialog(namesContainer: false, entries: 1));
        dialog.Should().BeNull();
        entries.Should().Equal(["Rename file"]);
    }

    [Fact]
    public void Photon_TheSamePartWithoutTheFlag_NamesTheEntry_AsItAlwaysDid()
    {
        var (dialog, entries) = Photon(Dialog(namesContainer: false, entries: 1));
        dialog.Should().BeNull();
        entries.Should().Equal(["Rename file"]);
    }
}
