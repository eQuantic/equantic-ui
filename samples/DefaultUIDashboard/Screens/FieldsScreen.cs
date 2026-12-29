using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
// The SDK puts the factories in scope in every file of an app. Named here as well because Photon's tests compile this
// file outside the SDK (CurasFieldDrawsItsBrandsLabelTests).
using static eQuantic.UI.Components.UI;

namespace eQuantic.Samples;

/// <summary>
/// Every field, in each place its label can sit, each state and each kind (#815), under the SDK's theme, Material's or
/// Cura's, chosen at the top. Cura's field at the end is a theme and nothing else: its label is 16 on 22, bold, in the
/// text colour.
/// </summary>
[Page("/fields", Title = "Fields — eQuantic Console")]
public sealed class FieldsScreen : StatefulComponent
{
    /// <summary>The screen's one level-1 heading.</summary>
    public const string Title = "Fields";

    private static readonly InputTheme Inside = new() { LabelPlacement = LabelPlacement.Inside };
    private static readonly InputTheme CutOut = new() { LabelPlacement = LabelPlacement.Cutout };

    /// <summary>Cura's fields, from a theme alone.</summary>
    public static IAppTheme Cura { get; } = PhotonTheme.Instance.With(input: new InputTheme
    {
        Rest = new FieldParts
        {
            Container = new PartStyle { Background = new ColorToken(Color.White, Color.FromRgb(0x17, 0x1A, 0x21)) },
            Label = new PartStyle { Type = new TypeStyle(16f, 22f, FontWeight.Bold, 0f, TypeScaling.Linear(1f, 2f)), Foreground = ColorRole.TextPrimary },
        },
    });

    private int _language;
    private string _name = "";
    private string _filled = "Ada Lovelace";
    private string _email = "ada";
    private string _amount = "12";
    private string _note = "";
    private string _search = "";
    private string _curaName = "";
    private int _city = -1;

    public override VisualNode Build(ComponentContext context)
    {
        var language = _language switch { 1 => MaterialTheme.Instance, 2 => Cura, _ => context.Theme };
        return Column(gap: Space.S5, children:
        [
            Text(Title, TypeRole.Heading, headingLevel: 1),
            SegmentedControl(["Photon", "Material", "Cura"], _language, index => SetState(() => _language = index),
                stretch: false),
            new Theme(language, Gallery()),
            Text("Cura, from a theme alone", TypeRole.Title, headingLevel: 2),
            new Theme(Cura, Narrow(TextInput(_curaName, value => SetState(() => _curaName = value), title: "Full name",
                placeholder: "Ada Lovelace", helper: Text("As your document writes it")))),
        ]);
    }

    private VisualNode Gallery()
    {
        var sections = Column(gap: Space.S5, children:
        [
            Section("Where the label sits",
            [
                TextInput(_name, value => SetState(() => _name = value), title: "Above the field"),
                TextInput(_name, value => SetState(() => _name = value), title: "Inside the field", style: Inside),
                TextInput(_name, value => SetState(() => _name = value), title: "Cut into the outline", style: CutOut),
            ]),
            Section("States",
            [
                TextInput(_filled, value => SetState(() => _filled = value), title: "Filled",
                    helper: Text("As your passport writes it")),
                TextInput(_email, value => SetState(() => _email = value), title: "In error",
                    error: Text("Enter a whole address")),
                TextInput("Lisbon", title: "Read only", readOnly: true),
                TextInput("Lisbon", title: "Disabled", disabled: true),
                TextInput("", title: "Disabled and empty", placeholder: "Nothing yet", disabled: true),
            ]),
            Section("Parts",
            [
                TextInput(_amount, value => SetState(() => _amount = value), title: "Amount", prefix: "$", suffix: ".00",
                    leading: Icon(Icons.Search)),
                TextInput(_filled, value => SetState(() => _filled = value), title: "With a button",
                    trailing: IconButton(Icon(Icons.Close), "Clear the name", size: SizeVariant.Small,
                        onPressed: () => SetState(() => _filled = ""))),
                TextInput(_note, value => SetState(() => _note = value), title: "Note", lines: 3,
                    helper: Text("Short"), counter: Text($"{_note.Length}/80")),
            ]),
            Section("Kinds",
            [
                TextInput("", title: "Email", kind: TextEntryKind.Email),
                TextInput("", title: "Phone", kind: TextEntryKind.Phone),
                TextInput("", title: "Website", kind: TextEntryKind.Url),
                TextInput("", title: "Quantity", kind: TextEntryKind.Number),
                TextInput("", title: "Password", obscure: true),
                SearchField(_search, value => SetState(() => _search = value), placeholder: "Search people"),
                Select(["Lisbon", "Porto", "Braga"], _city, index => SetState(() => _city = index), title: Text("City")),
                DatePicker(title: Text("Day")),
                TimePicker(title: Text("Hour")),
                NumberInput(null, null, Text("Guests")),
            ]),
        ]);
        if (_language != 1) return sections;
        return Column(gap: Space.S5, children:
        [
            sections,
            Section("Material, outlined",
            [
                TextInput(_name, value => SetState(() => _name = value), title: "Outlined",
                    style: MaterialFields.Outlined),
                TextInput(_filled, value => SetState(() => _filled = value), title: "Outlined and filled",
                    style: MaterialFields.Outlined, leading: Icon(Icons.Search)),
                TextInput(_email, value => SetState(() => _email = value), title: "Outlined in error",
                    error: Text("Enter a whole address"), style: MaterialFields.Outlined),
                TextInput("Lisbon", title: "Outlined and disabled", style: MaterialFields.Outlined, disabled: true),
            ]),
        ]);
    }

    private static VisualNode Section(string title, VisualNode[] fields) =>
        Column(gap: Space.S3, children:
        [
            Text(title, TypeRole.Title, headingLevel: 2),
            Narrow(Column(gap: Space.S4, children: fields)),
        ]);

    private static VisualNode Narrow(VisualNode content) =>
        Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 360 }, content);
}
