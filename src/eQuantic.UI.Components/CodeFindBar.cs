using System;
using System.Collections.Generic;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The find bar an editor draws over the top corner of its code (#1120): what to look for and how, which match the
/// selection is on, the two ways through them, and the replacement under it when it is asked for. It floats over the
/// code rather than pushing it down: code that jumps when find opens has lost the line the person was looking at.
/// <para>
/// It draws <see cref="CodeFind"/> and keeps nothing: every control runs the session, as a menu of the app's would.
/// Its keys are the editor's own bindings. In the code the keymap answers them. In the bar's fields no model hears a
/// key, so the bar is wrapped in a <see cref="Shortcut"/> for each chord the keymap gives the find's commands, one
/// keyboard tradition at a time, and an app that binds one to another key has it in both places.
/// </para>
/// </summary>
internal static class CodeFindBar
{
    /// <summary>The width of the two text fields.</summary>
    private const float FieldWidth = 168;

    /// <summary>The narrowest editor whose bar holds the find's choices beside its field. Under it they stand on a
    /// row of their own.</summary>
    private const float OneRowWidth = 480;

    /// <summary>What stands beside the find's field in its row, the bar's padding and its place in the editor counted.</summary>
    private const float BesideField = 190;

    /// <summary>The least a field is left with: a word can still be read in it.</summary>
    private const float LeastFieldWidth = 80;

    private static readonly KeyboardConvention[] Conventions = [KeyboardConvention.Apple, KeyboardConvention.Standard];

    /// <summary>
    /// The bar of <paramref name="editor"/>, <paramref name="available"/> wide at the most, its field the stop of
    /// <paramref name="field"/>. Whatever a control does goes through <paramref name="act"/>, which draws the editor
    /// again and tells the app what changed.
    /// </summary>
    internal static VisualNode Build(ComponentContext context, CodeEditorController editor, float available,
        FocusNode field, Action<Action> act)
    {
        var theme = context.Theme;
        var find = editor.Find;
        var replacing = find.IsReplacing;
        var narrow = available > 0 && available < OneRowWidth;
        var fieldWidth = narrow ? MathF.Max(LeastFieldWidth, MathF.Min(FieldWidth, available - BesideField)) : FieldWidth;

        var row = new Row(gap: Space.S1) { Cross = CrossAlign.Center };
        if (!editor.ReadOnly)
            row.Add(Press(replacing ? Icons.ChevronDown : Icons.ChevronRight, SdkStrings.ToggleReplace,
                () => act(() => find.IsReplacing = !replacing)));
        // Enter is the field's own, and goes on; ⇧Enter goes back, as in VS Code's.
        row.Add(new Shortcut(new Focus(new Box(new BoxStyle { Width = fieldWidth }, new TextEntry(find.Search.Text,
            typed => act(() => find.Search = find.Search with { Text = typed }),
            label: SdkStrings.Find,
            placeholder: SdkStrings.Find,
            description: find.Error,
            invalid: find.Error is not null,
            onSubmit: () => act(() => find.Next()),
            role: TypeRole.BodyL,
            autofocus: true,
            selectOnFocus: true)), focusNode: field),
            new KeyChord("Enter", KeyModifiers.Shift), () => act(() => find.Previous()), focusScoped: true));

        var choices = new Row(gap: Space.S1) { Cross = CrossAlign.Center };
        choices.Add(Choice("Aa", SdkStrings.MatchCase, find.Search.MatchCase,
            () => act(() => find.Search = find.Search with { MatchCase = !find.Search.MatchCase })));
        choices.Add(Choice("ab", SdkStrings.WholeWord, find.Search.WholeWord,
            () => act(() => find.Search = find.Search with { WholeWord = !find.Search.WholeWord })));
        choices.Add(Choice(".*", SdkStrings.UseRegex, find.Search.IsRegex,
            () => act(() => find.Search = find.Search with { IsRegex = !find.Search.IsRegex })));
        if (!narrow) row.Add(choices);

        row.Add(new LiveRegion(new Text(Counted(find), TypeRole.LabelSmall, theme.TextMuted, maxLines: 1)
        {
            Tabular = true,
        }));
        row.Add(Press(Icons.ChevronUp, SdkStrings.PreviousMatch, () => act(() => find.Previous())));
        row.Add(Press(Icons.ChevronDown, SdkStrings.NextMatch, () => act(() => find.Next())));
        row.Add(Press(Icons.Close, SdkStrings.CloseFind, () => act(() => find.Close())));

        var bar = new Column(gap: Space.S1);
        bar.Add(row);
        if (narrow) bar.Add(choices);
        if (find.Error is { } error)
            bar.Add(new LiveRegion(new Box(new BoxStyle { MaxWidth = OneRowWidth - 2 * Space.S4 },
                new Text(error, TypeRole.LabelSmall, theme.Colors(Variant.Destructive).Base))));
        if (replacing) bar.Add(Replacement(editor, fieldWidth, act));

        return Keyed(Coat(theme, bar, SizeValue.Hug), editor, IsFind, act);
    }

    /// <summary>What a field over the code wears, the find's, the go-to's and the rename's: a surface of its own, so the code under
    /// it does not show through.</summary>
    internal static Box Coat(IAppTheme theme, VisualNode child, SizeValue width) => new(new BoxStyle
    {
        Width = width,
        Background = theme.Surface,
        Foreground = theme.TextPrimary,
        Border = new Border(1, theme.Border),
        CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Medium)),
        Padding = EdgeInsets.Symmetric(Space.S2, Space.S1),
        Elevation = 2,
    }, child);

    /// <summary>
    /// <paramref name="child"/> with the chords <paramref name="editor"/> answers the commands <paramref name="which"/>
    /// takes with, while the keyboard is inside it. One the editor would not run now is bound and turned off, so a
    /// read-only editor leaves Ctrl+H to the browser and nothing moves in the tree. A chord of two keys is left to the
    /// code, whose keymap waits for its second half, and a key bound here may be that half: the keymap answers every one,
    /// so ⌘K ⌘F formats what is selected though ⌘F alone opens the bar (#1122).
    /// </summary>
    internal static VisualNode Keyed(VisualNode child, CodeEditorController editor, Func<CodeCommand, bool> which,
        Action<Action> act)
    {
        var keyed = child;
        foreach (var convention in Conventions)
        {
            foreach (var binding in CodeKeymap.Bindings(editor, convention))
            {
                if (binding.First is not null || !which(binding.Command)) continue;
                var chord = binding.Chord;
                keyed = new Shortcut(keyed, chord,
                    () => act(() => CodeKeymap.Handle(editor, chord.Key, chord.Modifiers, convention)),
                    focusScoped: true, enabled: editor.CanExecute(binding.Command), convention: convention);
            }
        }
        return keyed;
    }

    /// <summary>Whether <paramref name="command"/> opens the bar, which its chord does from anywhere in the editor.</summary>
    internal static bool Opens(CodeCommand command) => command is CodeCommand.Find or CodeCommand.FindReplace;

    private static bool IsFind(CodeCommand command) => Opens(command) || command is CodeCommand.FindNext
        or CodeCommand.FindPrevious or CodeCommand.ToggleFindMatchCase or CodeCommand.ToggleFindWholeWord
        or CodeCommand.ToggleFindRegex or CodeCommand.ReplaceOne or CodeCommand.ReplaceAll
        or CodeCommand.SelectAllMatches;

    /// <summary>What replaces a match, and the two ways to replace: Enter writes over one, and ⌘Enter on a Mac over
    /// every one, as VS Code has it, beside ⌥⌘Enter in both conventions.</summary>
    private static VisualNode Replacement(CodeEditorController editor, float fieldWidth, Action<Action> act)
    {
        var find = editor.Find;
        var row = new Row(gap: Space.S1) { Cross = CrossAlign.Center };
        row.Add(new Shortcut(new Box(new BoxStyle { Width = fieldWidth }, new TextEntry(find.Replacement,
            typed => act(() => find.Replacement = typed),
            label: SdkStrings.Replace,
            placeholder: SdkStrings.Replace,
            onSubmit: () => act(() => find.Replace()),
            role: TypeRole.BodyL)),
            new KeyChord("Enter", KeyModifiers.Command), () => act(() => find.ReplaceAll()), focusScoped: true,
            convention: KeyboardConvention.Apple));
        row.Add(new Button(SdkStrings.Replace, Variant.Ghost, SizeVariant.Small, () => act(() => find.Replace())));
        row.Add(new Button(SdkStrings.ReplaceAll, Variant.Ghost, SizeVariant.Small, () => act(() => find.ReplaceAll())));
        return row;
    }

    /// <summary>Which match the selection is on and how many there are, or that there are none; nothing with nothing
    /// looked for.</summary>
    private static string Counted(CodeFind find)
    {
        if (find.Search.Text.Length == 0) return "";
        var count = find.Matches.Count;
        if (count == 0) return SdkStrings.NoMatches;
        var current = find.Current;
        return SdkStrings.MatchPosition(current < 0 ? "?" : $"{current + 1}", $"{count}");
    }

    private static IconButton Press(Icons icon, string label, Action pressed) =>
        new(new Icon(icon), label, size: SizeVariant.Small, onPressed: pressed);

    /// <summary>One of the find's three choices: its mark, as VS Code draws it, tinted while it is on. The same mark is
    /// its selected icon, which is what has the button say it is off, where one that names none does not toggle.</summary>
    private static IconButton Choice(string mark, string label, bool on, Action pressed) =>
        new(new Text(mark, TypeRole.LabelSmall), label, on ? IconButtonKind.Tonal : IconButtonKind.Standard,
            SizeVariant.Small, pressed, selectedIcon: new Text(mark, TypeRole.LabelSmall), selected: on);
}
