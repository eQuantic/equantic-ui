using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A combobox is a nameable control (#2061): the anchored node whose panel is a listbox and whose anchor is a pressable,
/// the trigger a picker opens its list from, is named by the part beside it on every target, and one that names itself
/// keeps its own label, as a field does. Read on the web through <see cref="ComponentTester"/> and on Photon through
/// <see cref="PhotonHost.Semantics"/>, each asserted on its own side, and in the browser by <c>naming-parts.spec.ts</c>.
/// </summary>
public class NamingPartsNameAComboboxTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private sealed record Stop(SemanticRole Role, string? Name);

    private static IReadOnlyList<Stop> Web(VisualNode tree)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return [.. tester.Semantics.Where(stop => stop.Role is SemanticRole.ComboBox or SemanticRole.Dialog)
            .Select(stop => new Stop(stop.Role, NullIfEmpty(stop.Name)))];
    }

    private static IReadOnlyList<Stop> Photon(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, ThemeMode.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Where(stop => stop.Role is SemanticRole.ComboBox or SemanticRole.Dialog)
            .Select(stop => new Stop(stop.Role, NullIfEmpty(stop.Label)))];
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    /// <summary>A trigger a listbox hangs from, named by <paramref name="label"/> or by nothing.</summary>
    private static Anchored Combobox(string? label = null) =>
        new(new Pressable(new Text("Lisbon"), () => { }) { Label = label }, new Column(gap: 0))
        {
            PanelRole = AnchorPanelRole.Listbox,
        };

    private static Row WithAnIcon(string words)
    {
        var row = new Row(gap: 4);
        row.Add(new Icon(Icons.Info));
        row.Add(new Text(words));
        return row;
    }

    [Fact]
    public void AComboboxBesideAPart_IsNamedByIt()
    {
        var tree = () =>
        {
            var column = new Column(gap: 4);
            column.Add(new LabelPart(WithAnIcon("City")));
            column.Add(Combobox());
            return column;
        };

        Web(tree()).Should().Equal([new Stop(SemanticRole.ComboBox, "City")]);
        Photon(tree()).Should().Equal([new Stop(SemanticRole.ComboBox, "City")]);
    }

    [Fact]
    public void AComboboxThatNamesItself_KeepsItsLabel_AndThePartNamesTheDialog()
    {
        var tree = () =>
        {
            var column = new Column(gap: 4);
            column.Add(new LabelPart(new Text("Book a slot")));
            column.Add(Combobox("Arrival"));
            return new Overlay(column) { Modal = true, Open = true };
        };

        Web(tree()).Should().Equal(new Stop(SemanticRole.Dialog, "Book a slot"), new Stop(SemanticRole.ComboBox, "Arrival"));
        Photon(tree()).Should().Equal(new Stop(SemanticRole.Dialog, "Book a slot"), new Stop(SemanticRole.ComboBox, "Arrival"));
    }

    [Fact]
    public void APartBesideAComboboxAndAField_IsRefused_OnBothTargets()
    {
        const string refusal = "A LabelPart reaches a column holding 2 controls it could name, and it names none of them: "
            + "give each field its own Column or Group, with its label and its control inside (#1916).";
        var tree = () =>
        {
            var column = new Column(gap: 4);
            column.Add(new LabelPart(new Text("When")));
            column.Add(Combobox());
            column.Add(new TextEntry("", _ => { }));
            return column;
        };

        using var tester = new ComponentTester(Theme);
        var pump = () => tester.Pump(tree());
        pump.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(refusal);
        var host = new PhotonHost(tree(), Theme, ThemeMode.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var read = () => host.Semantics();
        read.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(refusal);
    }

    /// <summary>A picker is named by the words its title draws, an app's own component included, and by its semantic
    /// label over the title; with neither, the SDK's word for choosing a time names it.</summary>
    [Fact]
    public void ATimePicker_IsNamedByItsDrawnTitle_ThenByItsSemanticLabel_ThenByTheSdksWord()
    {
        var titled = () => new TimePicker(new TimeOnly(9, 30), _ => { }, title: WithAnIcon("Arrival"));
        var named = () => new TimePicker(new TimeOnly(9, 30), _ => { }, title: "Arrival", semanticLabel: "Arrival time");
        var bare = () => new TimePicker(new TimeOnly(9, 30), _ => { });

        Web(titled()).Should().Equal([new Stop(SemanticRole.ComboBox, "Arrival")]);
        Photon(titled()).Should().Equal([new Stop(SemanticRole.ComboBox, "Arrival")]);
        Web(named()).Should().Equal([new Stop(SemanticRole.ComboBox, "Arrival time")]);
        Photon(named()).Should().Equal([new Stop(SemanticRole.ComboBox, "Arrival time")]);
        Web(bare()).Should().Equal([new Stop(SemanticRole.ComboBox, SdkStrings.ChooseTime)]);
        Photon(bare()).Should().Equal([new Stop(SemanticRole.ComboBox, SdkStrings.ChooseTime)]);
    }

    [Fact]
    public void ASelect_IsNamedByItsDrawnTitle_OrByItsSemanticLabelOverIt()
    {
        var titled = () => new Select(["Lisbon", "Porto"], 0, _ => { }, title: WithAnIcon("City"));
        var named = () => new Select(["Lisbon", "Porto"], 0, _ => { }, title: "City", semanticLabel: "Destination city");

        Web(titled()).Should().Equal([new Stop(SemanticRole.ComboBox, "City")]);
        Photon(titled()).Should().Equal([new Stop(SemanticRole.ComboBox, "City")]);
        Web(named()).Should().Equal([new Stop(SemanticRole.ComboBox, "Destination city")]);
        Photon(named()).Should().Equal([new Stop(SemanticRole.ComboBox, "Destination city")]);
    }

    [Fact]
    public void ASelectWhoseTitleIsHidden_WithNoSemanticLabel_IsRefused()
    {
        using var tester = new ComponentTester(Theme);
        var reported = new List<Exception>();
        tester.Boundary.Report = (_, error) => reported.Add(error);

        tester.Pump(new Select(["Lisbon"], 0, _ => { }, title: "City") { TitleHidden = true });
        var host = new PhotonHost(new Select(["Lisbon"], 0, _ => { }, title: "City") { TitleHidden = true }, Theme,
            ThemeMode.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());

        tester.Boundary.Contained.Should().Equal(["Select"]);
        reported.Should().ContainSingle().Which.Message.Should().Contain("title is hidden is named by its semanticLabel");
        host.Boundary.Contained.Should().Equal(["Select"], "Photon contains the same refusal");
    }
}
