using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Checkbox (spec B11), CONTROLLED: the owner holds the value and passes
/// <see cref="Checked"/> + <see cref="OnChanged"/>. Its box, mark, label and state layer are the parts of its slot
/// (<see cref="CheckboxTheme"/>), at rest and in each condition. The WHOLE row (box + title) is the target, hit ≥ 48
/// via the Pressable contract. Tristate is real: a "select all" that is only partly true shows the DASH, never a tick.
/// v1 fence: the scale-pop motion joins later.
/// </summary>
public sealed class Checkbox : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2143).</summary>
    public Checkbox(bool @checked, Action? onChanged = null, VisualNode? title = null,
        SelectionControlsTheme? style = null, bool disabled = false, string? label = null, bool error = false,
        bool indeterminate = false)
    {
        Checked = @checked;
        OnChanged = onChanged;
        Title = title;
        Style = style;
        Disabled = disabled;
        Label = label;
        Error = error;
        Indeterminate = indeterminate;
    }

    public bool Checked { get; init; }
    public Action? OnChanged { get; init; }
    /// <summary>
    /// What is drawn beside the box: its words, or a node of the developer's own (#1607), Flutter's
    /// <c>CheckboxListTile.title</c>. A <c>string</c> converts to a node, and a <see cref="Text"/> that names
    /// nothing is drawn in <see cref="TypeRole.BodyM"/> on up to two lines, muted while disabled. The checkbox is
    /// named by the words inside it, on both targets.
    /// </summary>
    public VisualNode? Title { get; init; }

    /// <summary>What a reader hears for the box when nothing drawn names it, as <see cref="Switch.Label"/> is for a
    /// switch: a box in a table's row that selects the row, or one in a toolbar whose purpose its place shows (#2432).
    /// A <see cref="Title"/>, and a part that reaches the box, name it over this. The checked state is announced by the
    /// role's own attribute, so it never goes here.</summary>
    public string? Label { get; }

    public bool Disabled { get; }

    /// <summary>Validation state (e.g. required terms): the look's <see cref="CheckboxTheme.Error"/> set.</summary>
    public bool Error { get; }

    /// <summary>
    /// PARTLY true — the "select all" box over a mixed set. It fills like a checked box but shows a
    /// dash: a tick would claim every child is selected, which is exactly the thing that is not so.
    /// Pressing it is the caller's call (usually: select all, then clear). Wins over
    /// <see cref="Checked"/>, since indeterminate is a statement about the whole set.
    /// </summary>
    public bool Indeterminate { get; }

    /// <summary>
    /// This checkbox's own style, member by member ahead of the theme's <see cref="IAppTheme.SelectionControls"/>
    /// slot: a member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public SelectionControlsTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var layers = SelectionParts.Layers(theme, Style, slot => slot.Checkbox);
        var mixed = Indeterminate;
        var selected = Checked && !mixed;
        var parts = SelectionParts.Lay(layers, context.Density == Density.Compact,
            set => set.Rest, set => set.Compact, CheckboxParts.Merge,
            selected ? set => set.Selected : null,
            mixed ? set => set.Mixed : null,
            Error ? set => set.Error : null,
            Error && (selected || mixed) ? set => set.SelectedError : null);
        var gap = Style?.Checkbox?.Gap ?? theme.SelectionControls?.Checkbox?.Gap
            ?? SelectionControlsTheme.Default.Checkbox?.Gap ?? 0;

        var look = (parts?.Box ?? new PartStyle()).ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled);
        VisualNode? boxContent = null;
        if (selected || mixed)
        {
            var mark = (parts?.Mark ?? new PartStyle()).ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled);
            // A mark drawn on a box hands the glyph its ink from it.
            var boxed = SelectionParts.NeedsABox(mark);
            var glyph = new Icon(mixed ? Icons.Minus : Icons.Check, mark.Content?.IconSize ?? IconSize.Sm,
                boxed ? null : mark.Foreground);
            boxContent = (boxed ? new Box(mark, glyph) : (VisualNode)glyph).Centered();
        }

        var box = SelectionParts.Around(new Box(look, boxContent), look.Width.Value, look.Height.Value,
            parts?.StateLayer, theme, Disabled);

        var row = new Row(gap: gap) { Cross = CrossAlign.Center };
        row.Add(box);
        VisualNode content = row;
        if (Title is { } title)
        {
            // The title is the checkbox's label part, inside it, so it names the checkbox on both targets and a
            // heading beside the checkbox is no label it could take: that heading names the group around it, as it
            // did when the checkbox carried its words in a string. The part adds no geometry, so a long title still
            // shrinks and wraps inside the row.
            row.Add(new LabelPart(title));
            // The title's look, stated around the row for whatever the title is (#1607). A checkbox with no title
            // states no look, having no words to draw.
            content = new Box((parts?.Label ?? new PartStyle()).ApplyTo(
                new BoxStyle { Content = new ContentStyle { MaxLines = 2 } }, theme, Variant.Primary, Disabled), row);
        }

        // The STATE goes in aria-checked, never in the name. A label-less checkbox announcing
        // "Checked" twice over was noise, and a name that CHANGED with the state read as a
        // different control to assistive tech every time it toggled.
        return new Pressable(content, Disabled ? null : OnChanged,
            disabled: Disabled,
            role: PressableRole.Checkbox,
            selected: Checked,
            mixed: Indeterminate,
            // Named by its title, through the part around it (#1607), over the label a box with no words beside it
            // carries (#2432).
            label: Label);
    }
}
