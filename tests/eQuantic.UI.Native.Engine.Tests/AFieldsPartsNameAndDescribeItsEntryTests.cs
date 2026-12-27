using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// ONE CONTROL'S NAME AND DESCRIPTION ARE TWO CHANNELS (#815). A field whose label sits inside its container names its
/// entry at the node the two share, deeper than the node its supporting line shares with it: inside one
/// <see cref="Control"/> the description still reaches the control that was already named, and outside a control nothing
/// moves. Read on the web through <see cref="ComponentTester"/> and on Photon through <see cref="PhotonHost.Semantics"/>;
/// the browser's lowering is <c>naming-parts.spec.ts</c>.
/// </summary>
public class AFieldsPartsNameAndDescribeItsEntryTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private sealed record Stop(SemanticRole Role, string? Name, string? Description);

    private static IReadOnlyList<Stop> Web(VisualNode tree)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return [.. tester.Semantics.Where(stop => stop.Role is SemanticRole.TextField or SemanticRole.Button or SemanticRole.Dialog)
            .Select(stop => new Stop(stop.Role, NullIfEmpty(stop.Name), NullIfEmpty(stop.Description)))];
    }

    private static IReadOnlyList<Stop> Photon(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Where(stop => stop.Role is SemanticRole.TextField or SemanticRole.Button or SemanticRole.Dialog)
            .Select(stop => new Stop(stop.Role, NullIfEmpty(stop.Label), NullIfEmpty(stop.Description)))];
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    /// <summary>A label laid over its entry, the two in a stack, and the supporting line under them, beside a trailing
    /// button: the shape of a field whose label is inside its container.</summary>
    private static Column Inside(bool clear)
    {
        var stack = new Stack();
        stack.Add(new Positioned(new LabelPart(new Text("Email")), top: 0, start: 0));
        stack.Add(new TextEntry("", _ => { }));
        var row = new Row(gap: 4);
        row.Add(new Flexible(stack));
        if (clear) row.Add(new Pressable(new Text("x"), () => { }, label: "Clear"));
        var column = new Column(gap: 4);
        column.Add(new Box(new BoxStyle { Width = SizeValue.Fill }, row));
        column.Add(new DescriptionPart(new Text("We never share it")));
        return column;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InAControl_TheEntryIsNamedByTheLabelAndDescribedByTheLine(bool clear)
    {
        var expected = new List<Stop> { new(SemanticRole.TextField, "Email", "We never share it") };
        if (clear) expected.Add(new Stop(SemanticRole.Button, "Clear", null));

        Web(new Primitives.Control(Inside(clear))).Should().Equal(expected);
        Photon(new Primitives.Control(Inside(clear))).Should().Equal(expected);
    }

    /// <summary>Outside a control the rule is the one it was: a dialog's description beside a field named one node
    /// deeper stays the dialog's.</summary>
    [Fact]
    public void OutsideAControl_ADialogsDescriptionStaysTheDialogs()
    {
        var dialog = () =>
        {
            var field = new Column(gap: 4);
            field.Add(new LabelPart(new Text("Name")));
            field.Add(new TextEntry("", _ => { }));
            var column = new Column(gap: 8);
            column.Add(new DescriptionPart(new Text("The name is shared.")));
            column.Add(field);
            return new Overlay(column, modal: true, open: true);
        };
        var expected = new[]
        {
            new Stop(SemanticRole.Dialog, null, "The name is shared."),
            new Stop(SemanticRole.TextField, "Name", null),
        };

        Web(dialog()).Should().Equal(expected);
        Photon(dialog()).Should().Equal(expected);
    }

    private static TextInput Placed(LabelPlacement placement, string value) =>
        new(value, _ => { }, title: "Name", helper: "We never share it", style: new InputTheme { LabelPlacement = placement });

    /// <summary>Where the label sits changes nothing a field says, on either target.</summary>
    [Theory]
    [InlineData(LabelPlacement.Above)]
    [InlineData(LabelPlacement.Inside)]
    [InlineData(LabelPlacement.Cutout)]
    public void InEveryPlacement_TheFieldSaysTheSame(LabelPlacement placement)
    {
        foreach (var value in new[] { "", "Ada" })
        {
            var expected = new[] { new Stop(SemanticRole.TextField, "Name", "We never share it") };

            Web(Placed(placement, value)).Should().Equal(expected);
            Photon(Placed(placement, value)).Should().Equal(expected);
        }
    }

    /// <summary>With no script, the server's page raises the label of a field that holds a value: its entry shows the value
    /// with a placeholder for the browser to tell it by, and the field says nothing of its own that would override it.
    /// </summary>
    [Fact]
    public void AValueTheServerDraws_RaisesTheLabelWithNoScript()
    {
        var sink = new eQuantic.UI.Web.StyleSink();
        var html = eQuantic.UI.Web.HtmlRenderer.RenderNode(
            eQuantic.UI.Web.WebRealizer.Lower(Placed(LabelPlacement.Inside, "Ada"), Theme, TypeScale.None, sink).Render());

        html.Should().Contain("value=\"Ada\" placeholder=\" \"").And.NotContain("eq-unpopulated");
        sink.Css.Should().Contain(".eq-entry:is(:not(:placeholder-shown), :autofill)", "the label's raised look follows the entry");
    }
}
