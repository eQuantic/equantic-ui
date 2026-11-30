using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A control that names itself is claimed against the parts that name it, and a description part beside it, as its
/// node's one control, still describes it (#1609): a name and a description are two channels. Read on the web through
/// <see cref="ComponentTester"/> and on Photon through <see cref="PhotonHost.Semantics"/>, each asserted on its own side,
/// and in the browser's lowering by <c>naming-parts.spec.ts</c>.
/// </summary>
public class NamingPartsDescribeASelfNamedControlTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private sealed record Stop(SemanticRole Role, string? Name, string? Description);

    private static IReadOnlyList<Stop> Web(VisualNode tree)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return [.. tester.Semantics.Where(stop => stop.Role is SemanticRole.TextField or SemanticRole.Dialog)
            .Select(stop => new Stop(stop.Role, NullIfEmpty(stop.Name), NullIfEmpty(stop.Description)))];
    }

    private static IReadOnlyList<Stop> Photon(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, ThemeMode.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Where(stop => stop.Role is SemanticRole.TextField or SemanticRole.Dialog)
            .Select(stop => new Stop(stop.Role, NullIfEmpty(stop.Label), NullIfEmpty(stop.Description)))];
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    private static Overlay Dialog(params VisualNode[] children)
    {
        var column = new Column(gap: 8);
        foreach (var child in children) column.Add(child);
        return new Overlay(column) { Modal = true, Open = true };
    }

    [Fact]
    public void ADescriptionBesideAFieldThatNamesItself_DescribesIt()
    {
        var field = () =>
        {
            var column = new Column(gap: 4);
            column.Add(new TextEntry("", _ => { }) { Label = "Name" });
            column.Add(new DescriptionPart(new Text("Letters and digits.")));
            return column;
        };

        Web(field()).Should().Equal([new Stop(SemanticRole.TextField, "Name", "Letters and digits.")]);
        Photon(field()).Should().Equal([new Stop(SemanticRole.TextField, "Name", "Letters and digits.")]);
    }

    /// <summary>The move this rule makes, pinned as intended: a dialog's description standing in the one node with a field
    /// that names itself describes the field, where it described the dialog. A description meant for the dialog stands
    /// beside the field's own node, as the next case shows.</summary>
    [Fact]
    public void ADialogsDescriptionInTheNodeOfAFieldThatNamesItself_DescribesTheField()
    {
        var dialog = () => Dialog(
            new LabelPart(new Text("Rename file")),
            new DescriptionPart(new Text("The name is shared.")),
            new TextEntry("", _ => { }) { Label = "Name" });

        Web(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, "Rename file", null),
            new Stop(SemanticRole.TextField, "Name", "The name is shared."));
        Photon(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, "Rename file", null),
            new Stop(SemanticRole.TextField, "Name", "The name is shared."));
    }

    [Fact]
    public void ADialogsDescriptionBesideTheFieldsOwnNode_StaysTheDialogs()
    {
        var dialog = () =>
        {
            var field = new Column(gap: 4);
            field.Add(new LabelPart(new Text("Name")));
            field.Add(new TextEntry("", _ => { }));
            return Dialog(new LabelPart(new Text("Rename file")), new DescriptionPart(new Text("The name is shared.")), field);
        };

        Web(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, "Rename file", "The name is shared."),
            new Stop(SemanticRole.TextField, "Name", null));
        Photon(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, "Rename file", "The name is shared."),
            new Stop(SemanticRole.TextField, "Name", null));
    }

    [Fact]
    public void ALabelPartBesideAFieldThatNamesItself_NamesTheDialog_NeverTheField()
    {
        var dialog = () => Dialog(new LabelPart(new Text("Rename file")), new TextEntry("", _ => { }) { Label = "Name" });

        Web(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, "Rename file", null),
            new Stop(SemanticRole.TextField, "Name", null));
        Photon(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, "Rename file", null),
            new Stop(SemanticRole.TextField, "Name", null));
    }

    /// <summary>Beside two fields that name themselves a description describes neither, and is not refused: it is the
    /// dialog's, as it was.</summary>
    [Fact]
    public void ADescriptionBesideTwoFieldsThatNameThemselves_IsTheDialogs()
    {
        var dialog = () => Dialog(
            new DescriptionPart(new Text("Both are required.")),
            new TextEntry("", _ => { }) { Label = "First" },
            new TextEntry("", _ => { }) { Label = "Last" });

        Web(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, null, "Both are required."),
            new Stop(SemanticRole.TextField, "First", null),
            new Stop(SemanticRole.TextField, "Last", null));
        Photon(dialog()).Should().Equal(
            new Stop(SemanticRole.Dialog, null, "Both are required."),
            new Stop(SemanticRole.TextField, "First", null),
            new Stop(SemanticRole.TextField, "Last", null));
    }
}
