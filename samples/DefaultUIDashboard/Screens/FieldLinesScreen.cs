using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
// The SDK puts the factories in scope in every file of an app. Named here as well because Photon's tests compile this
// file outside the SDK (FieldLinesHostTests).
using static eQuantic.UI.Components.UI;

namespace eQuantic.Console;

/// <summary>
/// Fields of several lines beside one of a single line (#2836): a message with a glyph, a prefix and a button beside its
/// text, a reply that starts with an empty line above what it quotes, a form's notes, a summary that is given three lines
/// once it is long, while somebody types in it, and a comment sent from the keyboard. The page says how many lines the message
/// holds, since Enter writes one, and how many times the comment was sent, since Ctrl+Enter submits it (#2925).
/// <para>
/// The browser runs it (<c>tests/e2e/tests/field-lines.spec.ts</c>) and Photon lays it out (<c>FieldLinesHostTests</c>), and
/// both hold the same places: the box as tall as its lines, its first line where a field of one line has its text. The same
/// keys leave the same comment in both (<c>tests/e2e/fixtures/field-keys.json</c>).
/// </para>
/// </summary>
[Page("/form/lines", Title = "Fields of several lines — eQuantic Console")]
public sealed class FieldLinesScreen : StatefulComponent
{
    /// <summary>The name of the field a table of keys is typed in, on both targets.</summary>
    public const string Comment = "Comment";

    private readonly FormController _form = new();

    private string _subject = "Release notes";
    private string _message = "";
    private string _summary = "";
    private string _reply = "\n> Can it ship on Monday?";
    private string _comment = "";
    private int _sent;

    public FieldLinesScreen() => _form.Add("notes", rules: [Rules.Required("Write one line at least.")]);

    /// <summary>What the page says of a comment sent <paramref name="sent"/> times.</summary>
    public static string SentTimes(int sent) => sent == 0 ? "The comment was not sent." : $"The comment was sent {sent}x.";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var held = _message.Split('\n').Length;
        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        }, Column(gap: Space.S4, children:
        [
            Text("Fields of several lines", TypeRole.Heading, theme.TextPrimary),
            TextInput(_subject, value => SetState(() => _subject = value), "Subject", leading: Icon(Icons.Mail)),
            TextInput(_message, value => SetState(() => _message = value), "Message", placeholder: "What changed, and for whom",
                helper: "Enter starts a new line", leading: Icon(Icons.Person), prefix: "To all:",
                trailing: IconButton(Icon(Icons.Close), "Clear the message", onPressed: () => SetState(() => _message = "")),
                lines: 4),
            Group(Text(held == 1 ? "The message has 1 line." : $"The message has {held} lines.", TypeRole.BodyM, theme.TextSecondary), "Lines"),
            TextInput(_reply, value => SetState(() => _reply = value), "Reply", lines: 3),
            new FormInput(_form, "notes", "Notes", helper: "Only your team reads them", lines: 2),
            TextInput(_summary, value => SetState(() => _summary = value), "Summary", helper: "A long one takes three lines",
                lines: _summary.Length > 12 ? 3 : 1),
            Text(Comment, TypeRole.Label, theme.TextPrimary),
            Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Padding = EdgeInsets.All(Space.S3),
                Border = new Border(1, theme.BorderStrong),
                CornerRadius = new CornerRadii(Radius.Md),
            }, TextEntry(_comment, value => SetState(() => _comment = value), Comment, onSubmit: () => SetState(() => _sent++), lines: 3)),
            Group(Text(SentTimes(_sent), TypeRole.BodyM, theme.TextSecondary), "Sent"),
        ]));
    }
}
