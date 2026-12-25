using System.Globalization;
using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using eQuantic.UI.Web.Tests;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// ONE COMPONENT ANNOUNCES THE SAME ROLE, NAME, STATE AND ORDER ON EVERY TARGET (#339). The web writes
/// ARIA inline and Photon walks a semantics tree, and both are fed by the same component; nothing
/// compared them whole, which is how a radio, a tab and three more roles were a Button on every native
/// platform with every suite green.
/// <para>
/// THE SET IS DERIVED, never listed: every component of <see cref="ComponentCatalog"/>, built with
/// plausible arguments (<see cref="FactoryArguments"/>) or the catalog's override, and a
/// <see cref="Pressable"/> in every <see cref="PressableRole"/>. A component a screen reader hears
/// nothing from on either target has no semantic role and compares nothing. The curated cases below
/// add what plausible arguments cannot: real content, and a disclosure opened before the reading.
/// </para>
/// <para>
/// Each side is read the way its reader reads it: the web through <see cref="ComponentTester"/>, whose
/// semantics are what a screen reader announces from the markup the server writes, and Photon through
/// <see cref="PhotonHost.Semantics"/>, what the bridges hand VoiceOver and TalkBack. The two readings
/// are aligned by role and name, so one stop missing on a side is named as that stop, and the stops
/// both sides announce are compared field by field.
/// </para>
/// <para>
/// A difference fails the build unless the baseline names it, with its reason, and the baseline may
/// ONLY SHRINK: an entry is written by hand, and <c>EQ_UPDATE_SEMANTICS_PARITY_BASELINE=1</c> drops the
/// entries that no longer occur, keeping every reason, and never adds one.
/// </para>
/// </summary>
public class SemanticsParityTests(ITestOutputHelper output)
{
    private const string UpdateVariable = "EQ_UPDATE_SEMANTICS_PARITY_BASELINE";
    private const float Width = 1280f;
    private const float Height = 800f;
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>What one stop says, in the vocabulary's words, on either target.</summary>
    private readonly record struct Said(SemanticRole Role, string Name, string? Value, bool Disabled,
        SemanticCheck? Checked, bool? Selected, bool? Expanded, bool Current, int HeadingLevel, bool Invalid,
        string? Description)
    {
        public override string ToString() => $"{Role} \"{Name}\"";
    }

    /// <summary>
    /// The vocabulary's roles ARIA has no word for, and the word the web writes instead. A reading of the
    /// web can never say them, so Photon's reading is compared in the words both can say. A destination
    /// is a button the web marks current with <c>aria-current</c>, as <see cref="PressableRole.Destination"/>
    /// says; a code field is the multi-line text box a web reader hears. Each is the realizer's spelling,
    /// not one component's exception, which is why it is a table here and not a line of the baseline.
    /// </summary>
    private static readonly Dictionary<SemanticRole, SemanticRole> WebSpelling = new()
    {
        [SemanticRole.Destination] = SemanticRole.Button,
        [SemanticRole.CodeField] = SemanticRole.TextField,
    };

    /// <summary>One subject under comparison: what it is called in a difference, how a fresh instance of it
    /// is built (a stateful one keeps what a press did to it), and whether its one disclosure is opened
    /// before the reading.</summary>
    private sealed record Subject(string Name, Func<VisualNode> Build, bool Open = false);

    [Fact]
    public void EveryComponent_AnnouncesTheSameRolesNamesStatesAndOrder_OnTheWebAndPhoton()
    {
        var found = new SortedSet<string>(StringComparer.Ordinal);
        var compared = 0;
        foreach (var subject in Subjects())
        {
            var differences = Compare(subject, out var announced);
            if (announced) compared++;
            found.UnionWith(differences);
        }

        compared.Should().BeGreaterThan(40, "the derived set reaches every component with a semantic role");

        var path = ShrinkingBaseline.PathOf("semantics-parity.baseline.txt");
        var baseline = ShrinkingBaseline.Read(path);
        var unexplained = found.Where(entry => !baseline.ContainsKey(entry)).ToList();
        var stale = baseline.Keys.Where(entry => !found.Contains(entry)).ToList();

        // The whole list, which an assertion's message cuts short: it is what the baseline's author reads.
        foreach (var entry in unexplained) output.WriteLine($"unexplained: {entry}");
        foreach (var entry in stale) output.WriteLine($"stale: {entry}");

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1" && stale.Count > 0)
            ShrinkingBaseline.Write(path, baseline.Where(pair => found.Contains(pair.Key)));

        string.Join(Environment.NewLine, unexplained).Should().BeEmpty(
            "a component says the same thing to a screen reader on every target; a difference that is right "
            + $"is written by hand into {Path.GetFileName(path)}, with its reason");
        string.Join(Environment.NewLine, stale).Should().BeEmpty(
            $"the baseline may only shrink: these no longer differ, so their entries go ({UpdateVariable}=1)");
    }

    // ---- the subjects ----------------------------------------------------------------------------

    private static IEnumerable<Subject> Subjects()
    {
        foreach (var subject in Curated()) yield return subject;
        foreach (var role in Enum.GetValues<PressableRole>())
            yield return new Subject($"Pressable({role})",
                () => new Pressable(new Text("Choose"), () => { }) { Role = role });
        foreach (var type in ComponentCatalog.Components)
            yield return ComponentCatalog.Overrides.TryGetValue(type, out var build)
                ? new Subject(type.FullName!, build)
                : Derived(type);
    }

    /// <summary>The cases plausible arguments cannot make: real content, and an opened disclosure.</summary>
    private static IEnumerable<Subject> Curated()
    {
        yield return new("case tabs", () => new Tabs(["Overview", "Activity", "Settings"], 1, _ => { }));
        yield return new("case radio-group", () => new RadioGroup(["Standard", "Express"], 1, _ => { }, "Shipping"));
        yield return new("case segmented-control", () => new SegmentedControl(["All", "Income"], 0, _ => { }));
        yield return new("case select", () => new Select(["Lisbon", "Porto"], 0, _ => { }));
        yield return new("case select opened", () => new Select(["Lisbon", "Porto"], 0, _ => { }), Open: true);
        // A select named by its label, drawn or left to the form, the combobox's name on both targets (#1838).
        yield return new("case labelled select", () => new Select(["Lisbon", "Porto"], 0, _ => { }, title: "City"));
        yield return new("case labelled select, title hidden",
            () => new Select(["Lisbon", "Porto"], 0, _ => { }, title: "City", semanticLabel: "City",
                titleHidden: true));
        yield return new("case labelled select opened", () => new Select(["Lisbon", "Porto"], 0, _ => { }, title: "City"), Open: true);
        // A label of nothing but spaces is no label: no name and nothing drawn, on both targets (#1988).
        yield return new("case select labelled with spaces", () => new Select(["Lisbon", "Porto"], 0, _ => { }, title: "   "));
        yield return new("case time-picker", () => new TimePicker(new TimeOnly(9, 30), _ => { }, semanticLabel: "Arrival"));
        yield return new("case disabled select", () => new Select(["Lisbon", "Porto"], 0, _ => { }, disabled: true));
        yield return new("case disabled time-picker",
            () => new TimePicker(new TimeOnly(9, 30), _ => { }, semanticLabel: "Arrival", disabled: true));
        yield return new("case menu opened",
            () => new Menu(new Button("More"), [new MenuItem("Rename"), new MenuItem("Delete")], _ => { }), Open: true);
        yield return new("case date-picker opened",
            () => new DatePicker(new DateOnly(2026, 7, 17), _ => { }, title: "Departure"), Open: true);
        yield return new("case alert-dialog", () => ComponentCatalog.Page(new Dialog("Delete card?", "It cannot be undone.",
            [new DialogAction("Keep", null, Variant.Ghost), new DialogAction("Delete", null, Variant.Destructive)])));
        yield return new("case checkbox", () => new Checkbox(true, title: "Agree"));
        yield return new("case switch", () => new Switch(false));
        yield return new("case progress", () => new ProgressBar(0.42f));
        yield return new("case slider", () => new Slider(0.5f, _ => { }));
        yield return new("case text-input", () => new TextInput("ana@example.com", _ => { }, title: "Email"));
        // A field whose value fails its validation says so as its state on both targets (#1967).
        yield return new("case text-input invalid",
            () => new TextInput("ana@", _ => { }, title: "Email", error: "Enter a whole address"));
        // So does a code surface, and its description is heard after its name and value on both (#1078).
        yield return new("case code-surface invalid", () => CodeSurfaceOf("B0", invalid: true, description: "Reference isn't valid"));
        yield return new("case code-surface", () => CodeSurfaceOf("B7", invalid: false, description: null));
        yield return new("case editable combobox", () => EditableComboBox(open: true));
        yield return new("case editable combobox closed", () => EditableComboBox(open: false));
        yield return new("case editable combobox beside a word", () =>
        {
            var anchor = new Row(gap: 8);
            anchor.Add(new Text("Find", TypeRole.BodyM));
            anchor.Add(new TextEntry("al", _ => { }, label: "Place"));
            anchor.Add(new TextEntry("", _ => { }, label: "Note"));
            return new Anchored(anchor, new Pressable(new Text("Alpha", TypeRole.BodyM), () => { }) { Role = PressableRole.Option },
                open: true,
                panelRole: AnchorPanelRole.Listbox,
                activeIndex: 0);
        });
        yield return new("case merge a label and an editable combobox",
            () => new MergeSemantics(Line(new Text("Destination", TypeRole.BodyM), EditableComboBox(open: false))));
        yield return new("case image", () => new Image("https://example.com/a.png", 120, 80, ImageFit.Cover, "A harbour at dawn"));
        yield return new("case heading", () => new Text("Cards", TypeRole.Title, headingLevel: 2));
        yield return new("case list", () => new eQuantic.UI.Components.List(
            [new ListItem("Wi-Fi", "Photon-5G", onPressed: () => { }), new ListItem("Notifications")]));
        // A table and a grid, whose rows the web writes in bands and a reader reads through aria-owns.
        foreach (var role in Enum.GetValues<TableRole>())
            yield return new($"case table-view {role}", () => Table(role));
        yield return new("case table-viewport composed column by column", Viewport);

        // A subtree heard as one stop, or passed over (#1567): the stop a merge becomes and what it is named,
        // and what an exclusion leaves out, read alike on both targets.
        yield return new("case merge a switch and its label",
            () => new MergeSemantics(Line(new Text("Wi-Fi", TypeRole.BodyM), new Switch(true))));
        yield return new("case merge a checkbox and its description", () => new MergeSemantics(Line(
            new Checkbox(true, title: "Agree"), new Text("to the terms", TypeRole.BodyM))));
        yield return new("case merge read content", () => new MergeSemantics(Line(
            new Icon(Icons.Check, IconSize.Sm, label: "Paid"), new Text("Total", TypeRole.BodyM),
            new Text("42 EUR", TypeRole.BodyM))));
        yield return new("case merge two controls", () => new MergeSemantics(Line(
            new Text("Volume", TypeRole.BodyM), new Slider(0.5f, _ => { }), new Button("Mute"))));
        // A merge that is a heading and says nothing: an empty title, and one made only of controls (#2060).
        yield return new("case merge a heading with nothing to say", () => new AppBar("",
            leading: new IconButton(new Icon(Icons.ChevronLeft), "Back")));
        yield return new("case merge a heading of spaces", () => new MergeSemantics(new Text("  "), headingLevel: 1));
        yield return new("case merge a heading over a picture named with spaces", () => new MergeSemantics(
            new Image("logo.png", 96, 24, label: "  "), headingLevel: 1));
        yield return new("case merge a heading of a named group", () => new MergeSemantics(new Group(
            Line(new Image("logo.png", 96, 24), new Text("beta"))) { Label = "Acme" }, headingLevel: 1));
        yield return new("case merge a heading of controls alone", () => new MergeSemantics(
            Line(new Button("Mute"), new Button("Leave")), headingLevel: 1));
        yield return new("case merge a heading that is a link", () => new MergeSemantics(
            new Text("", spans: [new TextRun("Acme") { Destination = "/home" }]), headingLevel: 1));
        yield return new("case merge around an exclusion", () => new MergeSemantics(Line(
            new ExcludeSemantics(new Text("JD", TypeRole.BodyM)), new Text("Jane Doe", TypeRole.BodyM))));
        yield return new("case merge inside a merge", () => new MergeSemantics(Line(
            new MergeSemantics(Line(new Text("Wi-Fi", TypeRole.BodyM), new Text("On", TypeRole.BodyM))),
            new Text("Home", TypeRole.BodyM))));
        yield return new("case merge around a merged control", () => new MergeSemantics(Line(
            new Text("Home", TypeRole.BodyM),
            new MergeSemantics(Line(new Text("Wi-Fi", TypeRole.BodyM), new Switch(true))))));
        yield return new("case exclude", () => Line(
            new ExcludeSemantics(new Text("Decoration", TypeRole.BodyM)), new Text("Shown", TypeRole.BodyM)));
        yield return new("case exclude, not excluding",
            () => new ExcludeSemantics(new Text("Read", TypeRole.BodyM)) { Excluding = false });

        // A dialog named by the part that titles it (#1916): a part that is a composite, a part beside a label and
        // one that says nothing beside it, two parts, a part inside a layer that is no dialog, and a dialog panel.
        yield return new("case layer titled by a composite part", () => ComponentCatalog.Page(Layer(null, Lines(
            new LabelPart(Line(new Icon(Icons.Check, IconSize.Sm), new Text("Rename file", TypeRole.Title))),
            new Text("The name is shared.", TypeRole.BodyM)))));
        yield return new("case layer titled beside a label", () => ComponentCatalog.Page(Layer("Settings",
            new LabelPart(new Text("Rename file", TypeRole.Title)))));
        yield return new("case layer titled by a part that says nothing", () => ComponentCatalog.Page(Layer("Settings",
            new LabelPart(new Text("Rename file", TypeRole.Title, excludeFromSemantics: true)))));
        yield return new("case layer titled by two parts", () => ComponentCatalog.Page(Layer(null, Lines(
            new LabelPart(new Text("Step 2", TypeRole.Label)), new LabelPart(new Text("Payment", TypeRole.Title))))));
        yield return new("case part inside a layer that is no dialog", () => ComponentCatalog.Page(Layer("Editor",
            new Overlay(new LabelPart(new Text("Saved", TypeRole.BodyM)), modal: false))));
        yield return new("case dialog panel titled by its part", () => new Anchored(new Button("Pick"),
            Lines(new LabelPart(new Text("Pick a day", TypeRole.Title)), new Text("July", TypeRole.BodyM)),
            open: true,
            panelRole: AnchorPanelRole.Dialog));

        // The other nameables (#1916): a field named by the label beside it and described by the line under it, after
        // the description it carries; a group, a checkbox and a dialog named and described by their parts; and a
        // dialog's title over a field named by its own label, which the field keeps.
        yield return new("case field named by its label part", () => Lines(
            new LabelPart(new Text("Email", TypeRole.Label)), new TextEntry("", _ => { })));
        yield return new("case field described by its parts", () => Lines(
            new LabelPart(new Text("Email", TypeRole.Label)),
            new TextEntry("", _ => { }, description: "Required"),
            new DescriptionPart(new Text("We never share it.", TypeRole.Caption))));
        yield return new("case group named by its part", () => new Group(Lines(
            new LabelPart(new Text("Shipping", TypeRole.Title)), new Text("Two days", TypeRole.BodyM))));
        yield return new("case checkbox named by the part beside it", () => Line(
            new Pressable(new Box(new BoxStyle { Width = 22, Height = 22 }), () => { })
            {
                Role = PressableRole.Checkbox,
                Selected = true,
            },
            new LabelPart(new Text("I accept the terms", TypeRole.BodyM))));
        yield return new("case dialog named and described by its parts", () => ComponentCatalog.Page(Layer(null, Lines(
            new LabelPart(new Text("Delete file?", TypeRole.Title)),
            new DescriptionPart(new Text("It cannot be undone.", TypeRole.BodyM))))));
        yield return new("case dialog titled over a field that names itself", () => ComponentCatalog.Page(Layer(null,
            Lines(new LabelPart(new Text("Rename file", TypeRole.Title)),
                new TextEntry("notes.txt", _ => { }, label: "Name")))));
        // A part the fields beside it named themselves past names no check in another branch, and a field in a table's
        // cell is named by the part beside it as it is anywhere else (#1916).
        yield return new("case part left to a container by the fields beside it", () => Lines(
            Lines(new LabelPart(new Text("Contact", TypeRole.Title)), new TextEntry("", _ => { }, label: "Name")),
            new Pressable(new Box(new BoxStyle { Width = 22, Height = 22 }), () => { }) { Role = PressableRole.Checkbox }));
        yield return new("case field in a cell named by its part", FieldInACell);
    }

    /// <summary>A row of what a case reads, in order.</summary>
    private static Row Line(params VisualNode[] children)
    {
        var row = new Row(gap: 8);
        foreach (var child in children) row.Add(child);
        return row;
    }

    /// <summary>A column of what a case reads, in order.</summary>
    private static Column Lines(params VisualNode[] children)
    {
        var column = new Column(gap: 8);
        foreach (var child in children) column.Add(child);
        return column;
    }

    /// <summary>A modal layer holding <paramref name="content"/>, labelled <paramref name="label"/> when it is given.</summary>
    private static Overlay Layer(string? label, VisualNode content) => new(content, label: label);

    private static VisualNode Table(TableRole role) =>
        new TableView(new UniformTableSpans(6, 28), new UniformTableSpans(4, 96),
            (row, column) => new Text($"{row}:{column}", TypeRole.BodyM))
        {
            PinnedRows = 1,
            PinnedColumns = 1,
            Label = "Ledger",
            Role = role,
            CellRole = (row, column) => row == 0 ? TableCellRole.ColumnHeader
                : column == 0 ? TableCellRole.RowHeader
                : TableCellRole.Cell,
            Selected = (row, column) => column == 2 && row >= 2 && row <= 3,
            Current = new TableRange(3, 2),
        };

    /// <summary>A text field a listbox hangs from, the code editor's go-to in small (#1088): an editable
    /// combobox, the keyboard on its second option.</summary>
    private static VisualNode EditableComboBox(bool open)
    {
        var list = new Column(gap: 0);
        foreach (var (place, i) in new[] { ("Alpha", 0), ("Beta", 1) })
        {
            list.Add(new Pressable(new Text(place, TypeRole.BodyM), () => { })
            {
                Role = PressableRole.Option,
                Selected = i == 1,
            });
        }
        return new Anchored(new TextEntry("al", _ => { }, label: "Go to"), list,
            open: open,
            panelRole: AnchorPanelRole.Listbox,
            activeIndex: 1);
    }

    /// <summary>A viewport whose cells are added down the columns: both targets read the rows, each row's
    /// cells by column, whatever order they were added in.</summary>
    private static VisualNode Viewport()
    {
        var rows = new UniformTableSpans(2, 28);
        var columns = new UniformTableSpans(2, 96);
        var scroll = new TableScroll();
        scroll.Arrange(new Size(400, 300), columns.Total, rows.Total, 96, 28, reduceMotion: true);
        var viewport = new TableViewport(rows, columns, scroll) { Label = "Ledger", Role = TableRole.Table };
        foreach (var (row, column) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
            viewport.Add(new TableViewCell(row, column, new Text($"{row}:{column}", TypeRole.BodyM)));
        return viewport;
    }

    /// <summary>A viewport of one cell holding a field and the label part beside it.</summary>
    private static VisualNode FieldInACell()
    {
        var rows = new UniformTableSpans(1, 96);
        var columns = new UniformTableSpans(1, 240);
        var scroll = new TableScroll();
        scroll.Arrange(new Size(400, 300), columns.Total, rows.Total, 240, 96, reduceMotion: true);
        var viewport = new TableViewport(rows, columns, scroll) { Label = "Order", Role = TableRole.Table };
        viewport.Add(new TableViewCell(0, 0, Lines(new LabelPart(new Text("Quantity", TypeRole.Label)),
            new TextEntry("", _ => { }))));
        return viewport;
    }

    /// <summary>A component of an assembly beside this test, built through its widest constructor.</summary>
    private static Subject Derived(Type type) =>
        ComponentCatalog.TryWidest(type, out var constructor, out var arguments, out var why)
            ? new(type.FullName!, () => (VisualNode)constructor!.Invoke(arguments))
            : new(type.FullName!, () => throw new MissingMethodException(why));

    // ---- the comparison --------------------------------------------------------------------------

    private static List<string> Compare(Subject subject, out bool announced)
    {
        var web = Read(() => OnTheWeb(subject));
        var photon = Read(() => OnPhoton(subject));
        announced = web.Said.Count > 0 || photon.Said.Count > 0;

        var differences = new List<string>();
        if (web.Failure is not null || photon.Failure is not null)
        {
            if (web.Failure is not null) differences.Add($"{subject.Name}: not read on the web: {web.Failure}");
            if (photon.Failure is not null) differences.Add($"{subject.Name}: not read on Photon: {photon.Failure}");
            announced = true;
            return differences;
        }

        foreach (var (w, p) in Align(web.Said, photon.Said))
        {
            if (p is null) { differences.Add($"{subject.Name}: {w} is announced on the web only"); continue; }
            if (w is null) { differences.Add($"{subject.Name}: {p} is announced on Photon only"); continue; }
            Field("value", w.Value.Value, p.Value.Value);
            Field("disabled", w.Value.Disabled, p.Value.Disabled);
            Field("checked", w.Value.Checked, p.Value.Checked);
            Field("selected", w.Value.Selected, p.Value.Selected);
            Field("expanded", w.Value.Expanded, p.Value.Expanded);
            Field("current", w.Value.Current, p.Value.Current);
            Field("heading level", w.Value.HeadingLevel, p.Value.HeadingLevel);
            Field("invalid", w.Value.Invalid, p.Value.Invalid);
            Field("description", w.Value.Description, p.Value.Description);

            void Field<T>(string field, T onTheWeb, T onPhoton)
            {
                if (!EqualityComparer<T>.Default.Equals(onTheWeb, onPhoton))
                    differences.Add($"{subject.Name}: {w}: {field} is {Show(onTheWeb)} on the web and {Show(onPhoton)} on Photon");
            }
        }

        if (differences.Count == 0 && !web.Said.SequenceEqual(photon.Said))
            differences.Add($"{subject.Name}: the same stops are read in another order");
        return differences;
    }

    /// <summary>An empty value and none are the same silence to a reader: a field whose text is empty.</summary>
    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static string Show<T>(T value) => value switch
    {
        null => "none",
        string text => $"\"{text}\"",
        bool flag => flag ? "true" : "false",
        _ => value.ToString()!,
    };

    /// <summary>The two readings aligned by role and name, in order: the longest run of stops both sides
    /// announce, and every other stop on the side that announces it.</summary>
    private static List<(Said? Web, Said? Photon)> Align(IReadOnlyList<Said> web, IReadOnlyList<Said> photon)
    {
        static bool Same(Said a, Said b) => a.Role == b.Role && a.Name == b.Name;
        var lengths = new int[web.Count + 1, photon.Count + 1];
        for (var i = web.Count - 1; i >= 0; i--)
            for (var j = photon.Count - 1; j >= 0; j--)
                lengths[i, j] = Same(web[i], photon[j])
                    ? lengths[i + 1, j + 1] + 1
                    : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);

        var aligned = new List<(Said?, Said?)>();
        int x = 0, y = 0;
        while (x < web.Count && y < photon.Count)
        {
            if (Same(web[x], photon[y])) aligned.Add((web[x++], photon[y++]));
            else if (lengths[x + 1, y] >= lengths[x, y + 1]) aligned.Add((web[x++], null));
            else aligned.Add((null, photon[y++]));
        }
        while (x < web.Count) aligned.Add((web[x++], null));
        while (y < photon.Count) aligned.Add((null, photon[y++]));
        return aligned;
    }

    private sealed record Reading(IReadOnlyList<Said> Said, string? Failure);

    /// <summary>A side's reading, or why there is none: a component that throws on one target is a
    /// difference of its own, named by the exception's type.</summary>
    private static Reading Read(Func<IReadOnlyList<Said>> read)
    {
        try
        {
            return new(read(), null);
        }
        catch (Exception thrown)
        {
            var inner = thrown is TargetInvocationException { InnerException: { } cause } ? cause : thrown;
            return new([], inner.GetType().Name);
        }
    }

    private static IReadOnlyList<Said> OnTheWeb(Subject subject)
    {
        using var tester = new ComponentTester(Theme, width: Width);
        // Built in the culture both sides read in, as the Photon side builds it: a constructor that formats
        // would otherwise read the machine's.
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        VisualNode built;
        try { built = subject.Build(); }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture); }
        tester.Pump(built);
        if (subject.Open)
        {
            var trigger = tester.Semantics.Single(stop => stop.Expanded == false);
            tester.Tap(trigger.Role, trigger.Name);
            tester.Pump();
        }

        return tester.Semantics
            .Select(stop => new Said(stop.Role, stop.Name, NullIfEmpty(stop.Value), stop.Disabled, stop.Checked, stop.Selected,
                stop.Expanded, stop.Current, stop.HeadingLevel, stop.Invalid, stop.Description))
            .ToList();
    }

    private static IReadOnlyList<Said> OnPhoton(Subject subject)
    {
        // The culture the web side reads in (the component tester's default): a date the two format
        // differently would be the machine's culture talking, not the component.
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        var host = new PhotonHost(subject.Build(), Theme, TestSettings.Light, Width, Height);
        try
        {
            host.RenderFrame(new DisplayListBuilder());
            if (subject.Open)
            {
                host.Activate(host.Semantics().Single(stop => stop.Expanded == false).Id).Should().BeTrue();
                host.RenderFrame(new DisplayListBuilder(), 16);
            }

            return host.Semantics()
                .Select(stop => new Said(WebSpelling.GetValueOrDefault(stop.Role, stop.Role), stop.Label, NullIfEmpty(stop.Value), stop.Disabled, stop.Checked, stop.Selected,
                    stop.Expanded, stop.Current, stop.HeadingLevel, stop.Invalid, NullIfEmpty(stop.Description)))
                .ToList();
        }
        finally
        {
            host.Unmount();
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    /// <summary>A one-line code surface holding <paramref name="text"/>, named "Name box".</summary>
    private static VisualNode CodeSurfaceOf(string text, bool invalid, string? description) =>
        new CodeSurface(new Text(text, TypeRole.BodyM),
            new eQuantic.UI.Code.CodeEditorController(text, eQuantic.UI.Code.CodeLanguages.PlainText) { SingleLine = true })
        {
            Label = "Name box",
            Invalid = invalid,
            Description = description,
        };
}
