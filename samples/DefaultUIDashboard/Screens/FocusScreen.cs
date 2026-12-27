using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
// The SDK puts the factories in scope in every file of an app. Named here as well because Photon's tests compile this
// file outside the SDK (FocusNodeHostTests), the way they compile the dashboard's own gesture recognizer.
using static eQuantic.UI.Components.UI;

namespace eQuantic.Console;

/// <summary>
/// The keyboard focus moved from code (#1897): a search field wrapped in a <c>Focus</c> holding a
/// <see cref="FocusNode"/>, and under it a <c>FocusScope</c> of results, each wrapped in a <c>Focus</c> with a node of
/// its own. Enter in the field gives the first result the keyboard, the arrows walk the results through their nodes'
/// <c>NextFocus()</c> and <c>PreviousFocus()</c> and go on past the last one as Tab does, since the scope hands the walk
/// back to the page at its edge, and Escape gives the field the keyboard back. The line under the heading says what
/// holds the keyboard, told by each <c>Focus</c>'s <c>onFocusChange</c>.
/// <para>
/// Under them a keypad moves the keyboard by direction (#1898): its arrows call <c>FocusInDirection</c> on the key that
/// has it, and the manager picks the nearest key that way from where each is drawn, so Down from the 7 goes to the wide
/// 0 under it, which Tab's order never would, and Up takes the same path back to the 7. Tab goes on past the keypad, as
/// it does past the results: a scope's default would wrap it inside.
/// </para>
/// <para>
/// Under it a list of files, each with a button that deletes it after a dialog asks (#1899): the dialog starts on its safe
/// action, and gives the focus back to the button that opened it, or, when the file is gone, to the button now in its
/// place. Backspace on a file asks the same. "Delete them all" asks twice, and the two dialogs that close together give
/// the focus back to it.
/// </para>
/// <para>
/// One manager decides every move, written once in C#: the browser runs it transpiled and Photon runs this class
/// (<c>tests/e2e/tests/focus.spec.ts</c> on the web, <c>FocusNodeHostTests</c> on Photon, the same keys on both).
/// </para>
/// </summary>
[Page("/focus", Title = "Focus — eQuantic Console")]
public sealed class FocusScreen : StatefulComponent
{
    private static readonly string[] Cities = ["Lisbon", "Madrid", "Paris", "Rome", "Vienna"];

    /// <summary>The keypad's keys, in the order a phone's keypad reads them, the 0 last and as wide as a row.</summary>
    private static readonly string[] Keys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0"];

    /// <summary>The search field's node, held across every build like a controller.</summary>
    private readonly FocusNode _field = new();

    /// <summary>One node per city, at the city's index.</summary>
    private readonly FocusNode[] _results = [.. Cities.Select(_ => new FocusNode())];

    /// <summary>One node per key, at the key's index.</summary>
    private readonly FocusNode[] _keys = [.. Keys.Select(_ => new FocusNode())];

    private string _typed = "";

    private string _query = "";

    /// <summary>What holds the keyboard, as the last <c>onFocusChange</c> told it, or null.</summary>
    private string? _holder;

    private string _chosen = "No city chosen yet.";

    /// <summary>The files left in the list.</summary>
    private string[] _files = ["Contract", "Invoice", "Receipt"];

    /// <summary>The file a dialog asks about, or null when none is open.</summary>
    private string? _deleting;

    /// <summary>How many of the two dialogs that delete every file are open.</summary>
    private int _emptying;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var shown = Enumerable.Range(0, Cities.Length).Where(Matches).ToArray();

        VisualNode results = Column(gap: Space.S2, children: [.. shown.Select(Result)]);
        results = Shortcut(results, KeyChord.ArrowDown, () => Step(forward: true), focusScoped: true);
        results = Shortcut(results, KeyChord.ArrowUp, () => Step(forward: false), focusScoped: true);
        results = Shortcut(results, KeyChord.Escape, _field.RequestFocus, focusScoped: true);

        VisualNode keypad = Box(new BoxStyle { Width = 216 }, Column(gap: Space.S2, children: [
            Row(gap: Space.S2, children: [KeyCap(0), KeyCap(1), KeyCap(2)]),
            Row(gap: Space.S2, children: [KeyCap(3), KeyCap(4), KeyCap(5)]),
            Row(gap: Space.S2, children: [KeyCap(6), KeyCap(7), KeyCap(8)]),
            KeyCap(9),
        ]));
        keypad = Shortcut(keypad, KeyChord.ArrowUp, () => Move(TraversalDirection.Up), focusScoped: true);
        keypad = Shortcut(keypad, KeyChord.ArrowRight, () => Move(TraversalDirection.Right), focusScoped: true);
        keypad = Shortcut(keypad, KeyChord.ArrowDown, () => Move(TraversalDirection.Down), focusScoped: true);
        keypad = Shortcut(keypad, KeyChord.ArrowLeft, () => Move(TraversalDirection.Left), focusScoped: true);

        VisualNode page = Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text("Focus", TypeRole.Heading, theme.TextPrimary),
            Text("Search a city and press Enter: the first result takes the keyboard. The arrows walk the results "
                + "and on past the last one, and Escape goes back to the field.", TypeRole.BodyM, theme.TextSecondary),
            Group(Text(_holder is null ? "Nothing here has the keyboard." : $"The keyboard is on {_holder}.",
                TypeRole.BodyL, theme.TextPrimary), "Keyboard"),
            Focus(SearchField(_query, query => SetState(() => _query = query), "Search a city", onSubmit: OpenResults),
                focusNode: _field, onFocusChange: hasFocus => Heard("the search field", hasFocus)),
            Group(FocusScope(results, traversalEdgeBehavior: TraversalEdgeBehavior.ParentScope), "Results"),
            Focus(Button("Start over", Variant.Secondary, onPressed: StartOver),
                onFocusChange: hasFocus => Heard("Start over", hasFocus)),
            Group(Text(_chosen, TypeRole.BodyL, theme.TextPrimary), "Chosen"),
            Text("The arrows move the keyboard between the keys to the nearest one that way.", TypeRole.BodyM,
                theme.TextSecondary),
            Group(FocusScope(keypad, traversalEdgeBehavior: TraversalEdgeBehavior.ParentScope), "Keypad"),
            Group(Text(_typed.Length == 0 ? "Nothing typed yet." : $"Typed: {_typed}", TypeRole.BodyL, theme.TextPrimary),
                "Typed"),
            Text("A dialog takes the keyboard as it opens, and gives it back as it closes.", TypeRole.BodyM,
                theme.TextSecondary),
            Group(Column(gap: Space.S2, children: [.. _files.Select(FileRow)]), "Files"),
            Button("Delete them all", Variant.Secondary, onPressed: () => SetState(() => _emptying = 1)),
        ]));

        var layers = new List<VisualNode> { page };
        if (_deleting is { } file)
        {
            layers.Add(Dialog($"Delete {file}?", "The file goes for good.", [
                new DialogAction("Delete", Delete, Variant.Destructive),
                new DialogAction("Keep", () => SetState(() => _deleting = null), Variant.Ghost),
            ]));
        }
        if (_emptying >= 1)
        {
            layers.Add(Dialog("Delete them all?", "Every file of the list goes.", [
                new DialogAction("Go on", () => SetState(() => _emptying = 2), Variant.Destructive),
                new DialogAction("Keep them", () => SetState(() => _emptying = 0), Variant.Ghost),
            ]));
        }
        if (_emptying >= 2)
        {
            layers.Add(Dialog("Are you sure?", "There is no way back.", [
                new DialogAction("Delete them", () => SetState(() => { _files = []; _emptying = 0; }), Variant.Destructive),
                new DialogAction("Leave", () => SetState(() => _emptying = 0), Variant.Ghost),
            ]));
        }
        return Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [.. layers]);
    }

    /// <summary>A file and the button that asks to delete it, which Backspace on the row presses too.</summary>
    private VisualNode FileRow(string file) =>
        Shortcut(Button($"Delete {file}", Variant.Secondary, onPressed: () => SetState(() => _deleting = file)),
            new KeyChord("Backspace"), () => SetState(() => _deleting = file), focusScoped: true, key: file);

    private void Delete() => SetState(() =>
    {
        _files = [.. _files.Where(file => file != _deleting)];
        _deleting = null;
    });

    /// <summary>A key of the keypad, wrapped in a <c>Focus</c> with the key's node: three to a row, filling it, and the
    /// 0 as wide as the rows.</summary>
    private VisualNode KeyCap(int key) =>
        Focus(new Button(Keys[key], Variant.Secondary, onPressed: () => SetState(() => _typed += Keys[key]),
            expand: true),
            focusNode: _keys[key], onFocusChange: hasFocus => Heard($"the key {Keys[key]}", hasFocus));

    /// <summary>An arrow inside the keypad: the key that has the keyboard hands it to the nearest key that way.</summary>
    private void Move(TraversalDirection direction)
    {
        foreach (var node in _keys)
        {
            if (!node.HasPrimaryFocus) continue;
            node.FocusInDirection(direction);
            return;
        }
    }

    private bool Matches(int city) => Cities[city].Contains(_query, StringComparison.OrdinalIgnoreCase);

    private VisualNode Result(int city) =>
        Focus(Button(Cities[city], Variant.Secondary, onPressed: () => SetState(() => _chosen = $"Chosen: {Cities[city]}")),
            focusNode: _results[city], onFocusChange: hasFocus => Heard(Cities[city], hasFocus));

    /// <summary>Enter in the field: the first city shown takes the keyboard, once the frame has drawn it.</summary>
    private void OpenResults()
    {
        for (var city = 0; city < Cities.Length; city++)
        {
            if (!Matches(city)) continue;
            _results[city].RequestFocus();
            return;
        }
    }

    /// <summary>An arrow inside the results: the result that has the keyboard hands it on, as Tab would.</summary>
    private void Step(bool forward)
    {
        foreach (var node in _results)
        {
            if (!node.HasPrimaryFocus) continue;
            if (forward) node.NextFocus();
            else node.PreviousFocus();
            return;
        }
    }

    private void StartOver() => SetState(() =>
    {
        _query = "";
        _chosen = "No city chosen yet.";
        _typed = "";
        _files = ["Contract", "Invoice", "Receipt"];
        _field.RequestFocus();
    });

    /// <summary>A <c>Focus</c> heard its node gain or lose the keyboard. Of two that change in one move, the one that
    /// lost it may be told after the one that gained it, so a loss clears only its own name.</summary>
    private void Heard(string holder, bool hasFocus) => SetState(() =>
    {
        if (hasFocus) _holder = holder;
        else if (_holder == holder) _holder = null;
    });
}
