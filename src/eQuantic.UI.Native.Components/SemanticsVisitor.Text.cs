using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>Text and the editable surfaces — four words, and all four announce.</summary>
internal sealed partial class SemanticsVisitor
{
    /// <summary>A text a reader passes over: marked <see cref="Text.ExcludeFromSemantics"/>, unless a run
    /// of it links somewhere, since a link hidden from a reader that a keyboard still reaches is a trap.
    /// The web's <c>LowerText</c> reads the same.</summary>
    private static bool HiddenFromReaders(Text text) =>
        text.ExcludeFromSemantics && !(text.Spans?.Any(run => run.Destination is { Length: > 0 }) ?? false);

    /// <summary>
    /// PLAIN content, never Content: a paragraph with runs carries an EMPTY Content — the words live
    /// in the spans — so reading the field dropped the whole node and a styled paragraph reached a
    /// screen reader as nothing at all. PlainContent's own summary says it is what accessibility
    /// reads; this is the caller that was not doing it.
    /// <para>Text with nothing to say keeps walking rather than announcing an empty stop.</para>
    /// </summary>
    public bool Visit(Text node, LayoutNode laidOut)
    {
        // Drawn and never read: its words reached the reader another way.
        if (HiddenFromReaders(node)) return PureLayout;
        var announced = node.PlainContent.Length > 0
            ? Announce(new(SemanticRole.StaticText, IdOf(laidOut), laidOut.Bounds,
                node.PlainContent, null, false, HeadingLevel: node.HeadingLevel))
            : PureLayout;

        // A LINKED RUN announces after the paragraph that holds it, which is the order a reader
        // walks: the sentence, then the things inside it you can follow. Announced at the identity
        // the input route gives it, so the bridge's activate arrives at the same link the keyboard
        // stops on — a stop nothing names is the empty offer #256 spent two rounds removing.
        foreach (var link in RichTextRuns.LinksOf(laidOut, node.Under(_content).Align))
        {
            _parts.Runs.Add(link.Id);
            _nodes.Add(new SemanticNode(SemanticRole.Link, link.Id, link.Bounds, link.Text, null, false));
        }

        return announced;
    }

    /// <summary>
    /// The explicit Label names the field and the placeholder is said beside it
    /// (<see cref="SemanticNode.Placeholder"/>, #3010); a field with no label is named by its placeholder, said once
    /// (visually it vanishes under text). The VALUE is what the field holds, which is what its position keeps
    /// (<see cref="FieldText"/>): a reader hears the text the field draws.
    /// <para>
    /// A field a listbox hangs from is an EDITABLE COMBOBOX (#1088), named and valued the same way, with
    /// whether its list is open: the web's text control under that anchor carries <c>role="combobox"</c>
    /// and the list's active option (#1083), and a reader typing into the code editor's go-to field heard
    /// a plain text field here. The option the keyboard is on is announced from the field as it changes
    /// (<see cref="ComboAnnouncement"/>).
    /// </para>
    /// <para>A field whose value fails its validation says so as its state (#1967), as the web's
    /// <c>aria-invalid</c> does.</para>
    /// <para>A password field's value is the dots it draws, one for each code unit of the secret, as the web hands a
    /// reader a password input's (#2180): the text pattern reads a value by the character and finds text in it, and the
    /// secret is not the field's to hand out. The dots keep the secret's length, so the caret counts in them. And the
    /// node says it is a password's (#2256), so a reader names it so and does not echo what is typed.</para>
    /// </summary>
    public bool Visit(TextEntry node, LayoutNode laidOut)
    {
        var listbox = ListboxFieldOf(laidOut);
        var text = FieldText.Of(laidOut.Element, node);
        // A text entry is a nameable control: the parts that reach it name it over its label, and describe it after its
        // own description (#1916).
        var name = NameOf(laidOut, node.Label ?? node.Placeholder) ?? "";
        return Announce(new(listbox is null ? SemanticRole.TextField : SemanticRole.EditableComboBox,
            IdOf(laidOut), laidOut.Bounds, name,
            node.Obscure ? new string('\u2022', text.Length) : text, node.Disabled, Expanded: listbox?.Open,
            Invalid: node.Invalid,
            Description: DescriptionOf(laidOut, node.Description), Obscured: node.Obscure, ReadOnly: node.ReadOnly,
            Placeholder: node.Placeholder is { Length: > 0 } hint && hint != name ? hint : null));
    }

    /// <summary>The <see cref="Anchored"/> whose listbox this text control is the field of, or null: the nearest
    /// anchored node above it with a panel role, when that role is a listbox and this is the first text control of
    /// its anchor (<see cref="ComboAnnouncement.FieldOf"/>), as the web keys one text control per anchor.</summary>
    private static Anchored? ListboxFieldOf(LayoutNode laidOut)
    {
        for (var node = laidOut; node.Parent is { } parent; node = parent)
        {
            if (parent.Source is Anchored { PanelRole: not AnchorPanelRole.None } anchored)
                return anchored.PanelRole == AnchorPanelRole.Listbox && ReferenceEquals(ComboAnnouncement.FieldOf(parent), laidOut)
                    ? anchored
                    : null;
        }
        return null;
    }

    /// <summary>
    /// A multiline editable code surface — a text area to a screen reader, whose VALUE is what the model
    /// says a reader hears it hold (<see cref="ICodeSurfaceModel.Reading"/>, #1333): the code it draws is
    /// consumed with it, so the field and its text are one thing, as on the web.
    /// </summary>
    public bool Visit(CodeSurface node, LayoutNode laidOut)
    {
        // Invalid, and why, as a text entry's field says them (#1078); every shell reads both off the node. And where
        // the selection stands in the text it hands a reader, which the model keeps whether or not the surface has the
        // keyboard (#2180).
        var reading = node.Model.Reading;
        // And the whole text those lines are a part of, for the platforms whose readers fetch it themselves (#2262).
        var whole = node.Model.ReadWhole();
        // A surface a listbox hangs from is an editable combobox, as a text entry is (#989): a formula bar's field,
        // whose list stands outside its clip, with whether its list is open.
        var listbox = ListboxFieldOf(laidOut);
        Announce(new(listbox is null ? SemanticRole.CodeField : SemanticRole.EditableComboBox, IdOf(laidOut),
            laidOut.Bounds, node.Label ?? "", reading.Text, false, Expanded: listbox?.Open, Invalid: node.Invalid,
            Description: node.Description is { Length: > 0 } words ? words : null,
            Selection: new TextSelection(Math.Clamp(reading.Anchor, 0, reading.Text.Length),
                Math.Clamp(reading.Focus, 0, reading.Text.Length)),
            Whole: whole.Text.Length == reading.Text.Length && whole.Hidden is null ? null : whole));
        // What the surface OFFERS at its caret is no part of the code's text: after the field it
        // belongs to, its rows announce as options, the one the keyboard is on selected.
        for (var i = 1; i < laidOut.Children.Count; i++) SemanticsTree.Walk(laidOut.Children[i], this);
        return Consumed;
    }

    /// <summary>
    /// A spreadsheet's surface announces as the editable field that takes its keys, with its label, and what
    /// it draws inside after it: the grid its table is, with its headers and its cells (#1081). The field's
    /// value is what the grid says now (<see cref="SheetSurface.Announcement"/>), so a reader arriving on it
    /// hears where it is, and the field is the polite live region a shell marks, so the moves are heard
    /// wherever the reader is (web twin: the surface's hidden status).
    /// </summary>
    public bool Visit(SheetSurface node, LayoutNode laidOut)
    {
        Announce(new(SemanticRole.CodeField, IdOf(laidOut), laidOut.Bounds,
            node.Label ?? "", node.Announcement.Length > 0 ? node.Announcement : null, false,
            Live: LiveRegionUrgency.Polite));
        foreach (var child in laidOut.Children) SemanticsTree.Walk(child, this);
        return Consumed;
    }
}
