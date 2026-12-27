using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Spreadsheets;
// The SDK puts the factories in scope in every file of an app. Named here as well because Photon's tests compile this
// file outside the SDK (FieldFocusHostTests).
using static eQuantic.UI.Components.UI;
using static eQuantic.UI.Spreadsheets.SpreadsheetsUI;

namespace eQuantic.Console;

/// <summary>
/// The focus of what takes text (#1900): a field, an editor and a sheet each held by a <see cref="FocusNode"/>, asked for by
/// name and heard through a <c>Focus</c>. The first name takes the keyboard when the page appears, with its caret at the end
/// of what it holds, and Enter in it asks for the last name. The nickname is disabled until the box beside it is ticked, so
/// Tab goes past it, and ticking it asks for it. "Rename" swaps the file's name for a field that takes the keyboard with the
/// name selected, and "Open it" and "Open the ledger" put the keyboard in an editor and a sheet that were not there before the
/// press. A third digit of the code shows a note that asks for the keyboard as it appears, and does not take it from somebody
/// typing.
/// <para>
/// The browser runs it (<c>tests/e2e/tests/field-focus.spec.ts</c>) and Photon does (<c>FieldFocusHostTests</c>), by the same
/// keys.
/// </para>
/// </summary>
[Page("/focus/fields", Title = "Fields and focus — eQuantic Console")]
public sealed class FieldFocusScreen : StatefulComponent
{
    private readonly FocusNode _lastNode = new();
    private readonly FocusNode _nicknameNode = new();
    private readonly CodeEditor _editor = new("var total = 1;", "csharp") { Height = 120 };
    private readonly SheetController _ledger = new(rows: 6, cols: 3);

    private string _first = "Ada";
    private string _last = "";
    private string _nickname = "";
    private string _code = "";
    private string _note = "";
    private string _file = "App.cs";
    private bool _hasNickname;
    private bool _renaming;
    private bool _open;
    private bool _ledgerOpen;

    /// <summary>What holds the keyboard, as the last <c>onFocusChange</c> told it, or null.</summary>
    private string? _holder;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var rows = new List<VisualNode>
        {
            Text("Fields and focus", TypeRole.Heading, theme.TextPrimary),
            Group(Text(_holder is null ? "Nothing here has the keyboard." : $"The keyboard is on {_holder}.",
                TypeRole.BodyL, theme.TextPrimary), "Keyboard"),
            Shortcut(Heard("the first name", TextInput(_first, value => SetState(() => _first = value), "First name",
                autofocus: true)), KeyChord.Enter, _lastNode.RequestFocus, focusScoped: true),
            Heard("the last name", TextInput(_last, value => SetState(() => _last = value), "Last name",
                focusNode: _lastNode)),
            Checkbox(_hasNickname, ToggleNickname, "Has a nickname"),
            Heard("the nickname", TextInput(_nickname, value => SetState(() => _nickname = value), "Nickname",
                disabled: !_hasNickname, focusNode: _nicknameNode)),
            Heard("the code", TextInput(_code, value => SetState(() => _code = value), "Code")),
        };
        if (_code.Length >= 3)
            rows.Add(Heard("the note", TextInput(_note, value => SetState(() => _note = value), "Note", autofocus: true)));

        rows.Add(_renaming
            ? Heard("the file's name", Focus(TextEntry(_file, value => SetState(() => _file = value), "File name",
                onSubmit: () => SetState(() => _renaming = false), selectOnFocus: true), autofocus: true))
            : Row(gap: Space.S2, children: [
                Group(Text(_file, TypeRole.BodyL, theme.TextPrimary), "File"),
                Button("Rename", Variant.Secondary, onPressed: () => SetState(() => _renaming = true)),
                Button("Open it", Variant.Secondary, onPressed: Open),
                Button("Open the ledger", Variant.Secondary, onPressed: OpenLedger),
            ]));
        if (_open) rows.Add(Heard("the editor", _editor));
        if (_ledgerOpen) rows.Add(Heard("the ledger", Spreadsheet(_ledger, width: SizeValue.Fill, height: 180)));
        rows.Add(Heard("Done", Button("Done", Variant.Primary, onPressed: () => { })));

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        }, Column(gap: Space.S4, children: [.. rows]));
    }

    private void ToggleNickname()
    {
        SetState(() => _hasNickname = !_hasNickname);
        if (_hasNickname) _nicknameNode.RequestFocus();
    }

    /// <summary>Shows the editor and gives it the keyboard: the request is honoured by the write that first draws it.</summary>
    private void Open()
    {
        SetState(() => _open = true);
        _editor.Editor.FocusNode.RequestFocus();
    }

    private void OpenLedger()
    {
        SetState(() => _ledgerOpen = true);
        _ledger.FocusNode.RequestFocus();
    }

    /// <summary><paramref name="child"/> under a <c>Focus</c> that hears it gain or lose the keyboard. Of two that change in
    /// one move, the one that lost it may be told after the one that gained it, so a loss clears only its own name.</summary>
    private VisualNode Heard(string holder, VisualNode child) => Focus(child, onFocusChange: hasFocus => SetState(() =>
    {
        if (hasFocus) _holder = holder;
        else if (_holder == holder) _holder = null;
    }));
}
