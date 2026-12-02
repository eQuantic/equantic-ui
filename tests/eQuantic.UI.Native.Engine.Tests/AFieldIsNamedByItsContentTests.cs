using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A field's title names it and its helper or error describes it, through #1916's parts, on every target (#1609):
/// the web as <see cref="ComponentTester"/> reads the markup the server writes, Photon as
/// <see cref="PhotonHost.Semantics"/> hands its bridges. Each case is asserted on its own side rather than compared, so
/// a field named by nothing on both sides fails here where a parity case would pass. The browser's lowering is the
/// transpiled component, read by the runtime's specs.
/// </summary>
public class AFieldIsNamedByItsContentTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A title of the app's own, built after the field: its words exist only once it is built.</summary>
    private sealed class BillingTitle : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var row = new Row(gap: 4) { Cross = CrossAlign.Center };
            row.Add(new Icon(Icons.Mail, IconSize.Dense));
            row.Add(new Text("Billing email"));
            return row;
        }
    }

    private static IReadOnlyList<(string? Name, string? Description)> Web(VisualNode tree,
        SemanticRole role = SemanticRole.TextField)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return [.. tester.Semantics.Where(stop => stop.Role == role)
            .Select(stop => (NullIfEmpty(stop.Name), NullIfEmpty(stop.Description)))];
    }

    private static IReadOnlyList<(string? Name, string? Description)> Photon(VisualNode tree,
        SemanticRole role = SemanticRole.TextField)
    {
        var host = new PhotonHost(tree, Theme, ThemeMode.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Where(stop => stop.Role == role)
            .Select(stop => (NullIfEmpty(stop.Label), NullIfEmpty(stop.Description)))];
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    [Fact]
    public void ATitleThatIsAComponent_NamesTheEntry_ByTheWordsItDraws()
    {
        var field = () => new TextInput("", _ => { }, title: new BillingTitle());

        Web(field()).Should().Equal([("Billing email", null)]);
        Photon(field()).Should().Equal([("Billing email", null)]);
    }

    [Fact]
    public void AHelperDescribesTheEntry_AndAnErrorTakesItsPlace()
    {
        var helped = () => new TextInput("", _ => { }, title: "Email", helper: "We never share it.");
        var failed = () => new TextInput("ana@", _ => { }, title: "Email", helper: "We never share it.",
            error: "Enter a whole address");

        Web(helped()).Should().Equal([("Email", "We never share it.")]);
        Photon(helped()).Should().Equal([("Email", "We never share it.")]);
        Web(failed()).Should().Equal([("Email", "Enter a whole address")]);
        Photon(failed()).Should().Equal([("Email", "Enter a whole address")]);
    }

    /// <summary>A field inside a dialog keeps its parts: the dialog is named by its own title, never by the field's.</summary>
    [Fact]
    public void AFieldInADialog_KeepsItsTitle_AndTheDialogKeepsItsOwn()
    {
        static VisualNode Dialog()
        {
            var column = new Column(gap: 8);
            column.Add(new LabelPart(new Text("Rename file")));
            column.Add(new TextInput("", _ => { }, title: "Name", helper: "Letters and digits."));
            return new Overlay(column) { Modal = true, Open = true };
        }

        Web(Dialog()).Should().Equal([("Name", "Letters and digits.")]);
        Photon(Dialog()).Should().Equal([("Name", "Letters and digits.")]);
        Web(Dialog(), SemanticRole.Dialog).Should().Equal([("Rename file", null)]);
        Photon(Dialog(), SemanticRole.Dialog).Should().Equal([("Rename file", null)]);
    }

    /// <summary>An empty string draws nothing, as it did when the parts were strings: an empty error turns nothing red
    /// and an empty title reserves no gap above the box, on both targets.</summary>
    [Fact]
    public void AnEmptyTitleAndAnEmptyError_DrawNothing_AsTheEmptyStringsDidBefore()
    {
        var empty = () => new TextInput("", _ => { }, title: "", error: "");
        var bare = () => new TextInput("", _ => { });

        using var tester = new ComponentTester(Theme);
        tester.Pump(empty());
        tester.Semantics.Single(stop => stop.Role == SemanticRole.TextField).Invalid.Should().BeFalse();
        using var plainOnTheWeb = new ComponentTester(Theme);
        plainOnTheWeb.Pump(bare());
        tester.Html.Should().Be(plainOnTheWeb.Html, "the web writes nothing for an empty title or error either");

        var drawn = new PhotonHost(empty(), Theme, ThemeMode.Light, 800, 600);
        drawn.RenderFrame(new DisplayListBuilder());
        var plain = new PhotonHost(bare(), Theme, ThemeMode.Light, 800, 600);
        plain.RenderFrame(new DisplayListBuilder());
        var entry = drawn.Semantics().Single(stop => stop.Role == SemanticRole.TextField);
        entry.Invalid.Should().BeFalse();
        entry.Bounds.Y.Should().Be(plain.Semantics().Single(stop => stop.Role == SemanticRole.TextField).Bounds.Y,
            "an empty title reserves no title line and no gap above the box");
    }

    /// <summary>A form that draws its labels in a cell of its own, where a part beside a field would reach every field
    /// of the grid: each field is named by its semantic label, and the grid draws each label once.</summary>
    [Fact]
    public void AGridFormWhoseLabelsStandInTheirOwnCells_NamesEachFieldByItsSemanticLabel()
    {
        static VisualNode Form()
        {
            var grid = new Grid([GridTrack.Auto, GridTrack.Flex()], gap: 8);
            grid.Add(new Text("Email"));
            grid.Add(new TextInput("", _ => { }, semanticLabel: "Email"));
            grid.Add(new Text("Phone"));
            grid.Add(new TextInput("", _ => { }, semanticLabel: "Phone"));
            return grid;
        }

        Web(Form()).Select(field => field.Name).Should().Equal("Email", "Phone");
        Photon(Form()).Select(field => field.Name).Should().Equal("Email", "Phone");
    }

    /// <summary>A name and a description are two channels: a field named by its semantic label is still described by its
    /// own helper, and by its error in the helper's place, where the description used to climb to the dialog around it.</summary>
    [Fact]
    public void AFieldNamedByItsSemanticLabel_IsStillDescribedByItsHelper_ThenByItsError()
    {
        static VisualNode InADialog(VisualNode field)
        {
            var column = new Column(gap: 8);
            column.Add(new LabelPart(new Text("Contact")));
            column.Add(field);
            return new Overlay(column) { Modal = true, Open = true };
        }
        var helped = () => InADialog(new TextInput("", _ => { }, semanticLabel: "Email", helper: "We never share it."));
        var failed = () => InADialog(new TextInput("ana@", _ => { }, semanticLabel: "Email", helper: "We never share it.",
            error: "Enter a whole address"));

        Web(helped()).Should().Equal([("Email", "We never share it.")]);
        Photon(helped()).Should().Equal([("Email", "We never share it.")]);
        Web(failed()).Should().Equal([("Email", "Enter a whole address")]);
        Photon(failed()).Should().Equal([("Email", "Enter a whole address")]);
    }

    [Fact]
    public void ASemanticLabel_NamesTheFieldOverItsTitle_WithTheAffixesAfterIt()
    {
        var price = () => new MoneyInput(1250, _ => { }, title: "Cost", Currency.Euro, semanticLabel: "Price");

        Web(price()).Select(field => field.Name).Should().Equal("Price (€)");
        Photon(price()).Select(field => field.Name).Should().Equal("Price (€)");
    }

    /// <summary>A title built from styled runs keeps its words in them and not in its content: it is drawn and names
    /// the field as a plain one does, rather than being taken for an empty string.</summary>
    [Fact]
    public void ATitleBuiltFromStyledRuns_IsDrawn_AndNamesTheEntry()
    {
        var styled = () => new TextInput("", _ => { }, title: new Text("")
        {
            Spans = [new TextRun("Billing ") { Weight = FontWeight.Bold }, new TextRun("email")],
        });

        Web(styled()).Should().Equal([("Billing email", null)]);
        Photon(styled()).Should().Equal([("Billing email", null)]);
    }

    /// <summary>A build that throws is contained by the page's boundary, which names the component and hands the
    /// error to its report: the refusal reaches the developer on both targets, saying what to write.</summary>
    [Fact]
    public void AHiddenTitleWithNoSemanticLabel_IsRefused_OnBothTargets()
    {
        var hidden = () => new TextInput("", _ => { }, title: "Email") { TitleHidden = true };
        var blank = () => new TextInput("", _ => { }, title: "Email", semanticLabel: "   ") { TitleHidden = true };

        using var tester = new ComponentTester(Theme);
        var reported = new List<Exception>();
        tester.Boundary.Report = (_, error) => reported.Add(error);
        tester.Pump(hidden());
        using var spaces = new ComponentTester(Theme);
        spaces.Pump(blank());
        spaces.Boundary.Contained.Should().Equal(["TextInput"], "a semantic label of nothing but spaces is no name");
        var host = new PhotonHost(hidden(), Theme, ThemeMode.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());

        tester.Boundary.Contained.Should().Equal(["TextInput"]);
        reported.Should().ContainSingle().Which.Message.Should().Contain("title is hidden is named by its semanticLabel");
        host.Boundary.Contained.Should().Equal(["TextInput"]);
    }
}
