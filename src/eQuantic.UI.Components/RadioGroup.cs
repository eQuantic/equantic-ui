using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's RadioGroup (spec B13), CONTROLLED: a group always has exactly one value —
/// selection moves, never clears. Each option's ring, dot, label and state layer, and the group's title, are the parts
/// of its slot (<see cref="RadioTheme"/>), at rest and selected. Each row is a full-width target. ONE Tab stop for the whole group — the <see cref="Adjustable"/> wrapper — and the
/// arrows walk the choice with wrap-around, exactly the native <c>&lt;input type=radio&gt;</c>
/// contract; each row is a <c>role="radio"</c> with its checked-ness stated, out of the tab
/// order, still pressable by pointer. v1 fences: the dot scale motion joins the animation
/// system; <c>aria-activedescendant</c> joins the shared id machinery.
/// </summary>
public sealed class RadioGroup : StatelessComponent
{
    public RadioGroup(IReadOnlyList<string> options, int selected, Action<int>? onChanged = null,
        VisualNode? title = null, Func<int, VisualNode>? optionBuilder = null, SelectionControlsTheme? style = null)
    {
        Options = options;
        Selected = selected;
        OnChanged = onChanged;
        Title = title;
        OptionBuilder = optionBuilder;
        Style = style;
    }

    /// <summary>The options' names: each one's accessible name, and what it shows when no
    /// <see cref="OptionBuilder"/> draws it.</summary>
    public IReadOnlyList<string> Options { get; init; }
    public int Selected { get; init; }
    public Action<int>? OnChanged { get; init; }

    /// <summary>
    /// The group's heading, drawn above the options: its words, or a node of the developer's own (#1607). A
    /// <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is drawn in
    /// <see cref="TypeRole.Caption"/> on one line, in the muted colour. It names the group, as a field's label names
    /// the field: the heading is the part beside the group (#1916).
    /// </summary>
    public VisualNode? Title { get; init; }

    public bool Disabled { get; init; }

    /// <summary>
    /// Draws what an option shows, by its index, beside the ring the group keeps: an icon and a line
    /// of help, a price beside the name. The option's name in <see cref="Options"/> stays its accessible
    /// name, and the content takes the option's colour where it names none. Null draws the name.
    /// </summary>
    public Func<int, VisualNode>? OptionBuilder { get; init; }

    /// <summary>
    /// This group's own style, member by member ahead of the theme's
    /// <see cref="IAppTheme.SelectionControls"/> slot: a member left null is the slot's, and one the slot
    /// leaves null is the default.
    /// </summary>
    public SelectionControlsTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var layers = SelectionParts.Layers(theme, Style, slot => slot.Radio);
        var compact = context.Density == Density.Compact;
        var rest = SelectionParts.Lay(layers, compact, set => set.Rest, set => set.Compact, RadioParts.Merge);
        var chosen = SelectionParts.Lay(layers, compact, set => set.Rest, set => set.Compact, RadioParts.Merge,
            set => set.Selected);
        var numbers = RadioTheme.Merge(RadioTheme.Merge(SelectionControlsTheme.Default.Radio, theme.SelectionControls?.Radio),
            Style?.Radio);

        var options = new Column(gap: numbers?.OptionGap ?? 0) { Width = SizeValue.Fill };
        for (var i = 0; i < Options.Count; i++)
        {
            var isSelected = i == Selected;
            var index = i;
            var parts = isSelected ? chosen : rest;

            var ring = (parts?.Ring ?? new PartStyle()).ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled);
            var dot = isSelected
                ? new Box((parts?.Dot ?? new PartStyle()).ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled)).Centered()
                : null;
            var circle = SelectionParts.Around(new Box(ring, dot), ring.Width.Value, ring.Height.Value,
                parts?.StateLayer, theme, Disabled);

            var row = new Row(gap: numbers?.Gap ?? 0)
            {
                Cross = CrossAlign.Center,
                Width = SizeValue.Fill,
                Height = numbers?.RowHeight ?? 0,
            };
            row.Add(circle);
            var stated = parts?.Label ?? new PartStyle();
            var label = stated.ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled);
            // Beyond its ink and its type, what the label states is drawn on a box around the words.
            var boxed = !(stated with { Role = null, Type = null, Foreground = null, Disabled = null }).StatesNothing();
            // The builder draws the content and the group keeps the chrome: the ring, the row's target
            // and its name. The content takes the option's colour from the box around it.
            if (OptionBuilder is { } build)
                row.Add(new Box(boxed ? label : new BoxStyle { Foreground = label.Foreground }, build(index)));
            else
            {
                var text = new Text(Options[i], label.Content?.Role ?? TypeRole.BodyM, label.Foreground, maxLines: 1,
                    styleOverride: label.Content?.Type);
                row.Add(boxed ? new Box(label, text) : text);
            }

            // The selected row presses to nothing, exactly as a native radio does — and each row
            // states what it is: a radio, checked or not, outside the tab order (the group is
            // the Tab stop).
            options.Add(new Pressable(row,
                Disabled || OnChanged is null || isSelected ? null : () => OnChanged(index))
            {
                Disabled = Disabled,
                Label = Options[i],
                Role = PressableRole.Radio,
                Selected = isSelected,
            });
        }

        // The group is ONE Tab stop and the arrows move the choice, wrapping at the ends — the
        // native radio group contract, and the same mechanism the SegmentedControl rides.
        VisualNode group = options;
        var isGroup = false;
        if (!Disabled && OnChanged is { } changed && Options.Count > 0)
        {
            isGroup = true;
            var count = Options.Count;
            // No label: the heading beside the group names it, through its part, on both targets (#1607).
            group = new Adjustable(options,
                direction => changed((Selected + direction + count) % count),
                role: AdjustableRole.Radiogroup);
        }

        var column = new Column(gap: Space.S1) { Width = SizeValue.Fill };
        if (Title is { } title)
        {
            // The heading's look, which the box states for whatever the title is: a string or a bare Text is drawn
            // as the label always was.
            var look = (rest?.Title ?? new PartStyle()).ApplyTo(
                new BoxStyle { Content = new ContentStyle { MaxLines = 1 } }, theme, Variant.Primary);
            // The heading names the radio group through its part, and only a radio group: a disabled one, one nothing
            // changes or one with no options is none, and the part would reach the group around it as a second
            // heading. It is then drawn and read where it stands, as the text it always was.
            var heading = new Box(look, title);
            column.Add(isGroup ? new LabelPart(heading) : heading);
        }
        column.Add(group);
        return column;
    }
}
