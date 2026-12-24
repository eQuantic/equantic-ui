using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// The note in the middle of the <see cref="TrailLog"/> (#2067): a heading that opens and closes it, a field to write in,
/// and the lines of the note while it is open. It holds its own state, and says to nobody how tall it is: the scroll view
/// measures it, closed and open.
/// <para>
/// Each of its lines is a fixed height, so the browser and Photon measure one number whatever font each draws with, and one
/// table can hold them both (<c>tests/e2e/fixtures/sliver-to-box-adapter.json</c>). Text left to wrap works the same way.
/// </para>
/// </summary>
public sealed class TrailNote : StatefulComponent
{
    /// <summary>The note's words, which its heading and its tests name it by.</summary>
    public const string Heading = "Note from the ridge";

    /// <summary>What the field is called to a reader, and in its tests.</summary>
    public const string FieldLabel = "Your note";

    /// <summary>The heading's height.</summary>
    public const float HeadingExtent = 56;

    /// <summary>The height the field stands in.</summary>
    public const float FieldExtent = 64;

    /// <summary>One line of the open note.</summary>
    public const float LineExtent = 32;

    /// <summary>What the note says while it is open.</summary>
    public static readonly IReadOnlyList<string> Lines =
    [
        "Fog until nine, then clear to the coast.",
        "The gate is stiff: lift it, do not push.",
        "Two vultures over the south face at noon.",
        "Water at the shelter, none at the summit.",
        "Back before the wind turns.",
    ];

    /// <summary>How tall the note is closed: the heading and the field.</summary>
    public const float ClosedExtent = HeadingExtent + FieldExtent;

    private bool _open;
    private string _words = "";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        List<VisualNode> note =
        [
            Pressable(
                Line(HeadingExtent, Row(cross: CrossAlign.Center, main: MainAlign.SpaceBetween, width: SizeValue.Fill,
                    height: SizeValue.Fill, children: [
                        Text(Heading, TypeRole.Title, theme.TextPrimary, maxLines: 1),
                        Text(_open ? "Close" : "Open", TypeRole.Label, theme.LinkColor, maxLines: 1),
                    ])),
                onPressed: () => SetState(() => _open = !_open), label: Heading, expanded: _open),
            Line(FieldExtent, TextInput(_words, value => SetState(() => _words = value),
                placeholder: "What did you see?", size: SizeVariant.Medium, semanticLabel: FieldLabel)),
        ];
        if (_open)
            foreach (var line in Lines)
                note.Add(Line(LineExtent, Text(line, TypeRole.BodyM, theme.TextSecondary)));

        return Box(new BoxStyle { Width = SizeValue.Fill, Background = theme.SurfaceSubtle },
            Column(width: SizeValue.Fill, children: [.. note]));
    }

    /// <summary>A line of the note: across it, <paramref name="extent"/> tall, its content in from both sides.</summary>
    private static VisualNode Line(float extent, VisualNode content) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fixed(extent),
            Padding = EdgeInsets.Symmetric(Space.S4, 0),
        }, content);
}
