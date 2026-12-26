using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Chip / Tag (spec B8): one size (chips don't scale with the Size enum), drawn from the recipes of its
/// slot (<see cref="ChipTheme"/>, <see cref="ChipTheme.Default"/>). Filter chips toggle and show a check while selected;
/// Input chips remove their value through a real glyph (48dp hit through Pressable); Tags are annotations.
/// </summary>
public sealed class Chip : StatelessComponent
{
    public Chip(VisualNode child, ChipKind kind = ChipKind.Filter, bool selected = false,
        Action? onPressed = null, Action? onRemove = null, VisualNode? avatar = null, ChipTheme? style = null)
    {
        Child = child;
        Avatar = avatar;
        Kind = kind;
        Selected = selected;
        OnPressed = onPressed;
        OnRemove = onRemove;
        Style = style;
    }

    /// <summary>
    /// What the chip shows: its words, or a node of the developer's own (#1607). A <c>string</c> converts to a
    /// node, and a <see cref="Text"/> that names nothing is drawn in the chip's label style, on one line, in its
    /// text colour. A pressable chip is named by the words inside it, on both targets.
    /// </summary>
    public VisualNode Child { get; init; }

    /// <summary>
    /// Drawn before <see cref="Child"/>, at the chip's icon size and in its text colour: a person's picture, an
    /// icon (Flutter's <c>Chip.avatar</c>). A selected filter chip draws its check in this place, so the chip keeps
    /// its width when it toggles.
    /// </summary>
    public VisualNode? Avatar { get; init; }

    public ChipKind Kind { get; init; }
    public bool Selected { get; init; }
    public Action? OnPressed { get; init; }
    public Action? OnRemove { get; init; }

    /// <summary>A disabled chip is not pressed, nor its value removed, and takes its look's disabled state.</summary>
    public bool Disabled { get; init; }

    /// <summary>Status tint for Tag chips (Subtle pair); ignored by Filter (Primary-driven).</summary>
    public Variant Variant { get; init; } = Variant.Secondary;

    /// <summary>
    /// This chip's own style, member by member ahead of the theme's <see cref="IAppTheme.Chip"/>
    /// slot: a member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ChipTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // Three layers of recipes, the nearest last: the SDK's own (where the theme's slot is not it), the theme's Chip
        // slot and the chip's own style.
        var slot = theme.Chip;
        var own = ChipTheme.Default;
        var floor = ReferenceEquals(slot, own) ? null : own;
        var compact = context.Density == Density.Compact;

        var laid = Rest(floor, null, compact);
        laid = Rest(slot, laid, compact);
        laid = Rest(Style, laid, compact);
        var lead = PartStyle.Merge(PartStyle.Merge(floor?.Icon?.Of(Kind), slot?.Icon?.Of(Kind)), Style?.Icon?.Of(Kind));
        if (Selected)
        {
            laid = PartStyle.Merge(laid, floor?.Selected?.Of(Kind));
            laid = PartStyle.Merge(laid, slot?.Selected?.Of(Kind));
            laid = PartStyle.Merge(laid, Style?.Selected?.Of(Kind));
            lead = PartStyle.Merge(lead, floor?.SelectedIcon?.Of(Kind));
            lead = PartStyle.Merge(lead, slot?.SelectedIcon?.Of(Kind));
            lead = PartStyle.Merge(lead, Style?.SelectedIcon?.Of(Kind));
        }

        // The box states what a chip is (one line, as tall as its look says or else a small control); the look is laid
        // over it, and states the label's type and ink for whatever the child and the avatar are (#1607).
        var pressable = Kind == ChipKind.Filter && OnPressed != null;
        var drawn = (laid ?? new PartStyle()).ApplyTo(new BoxStyle
        {
            Height = ControlMetrics.Height(context, SizeVariant.Small),
            Content = new ContentStyle { MaxLines = 1 },
        }, theme, Variant, Disabled);
        // Only what is pressed reacts: a cursor over a label that answers is a promise of a press that never comes.
        if (!pressable) drawn = drawn with { Hover = null, Focus = null, Pressed = null };

        var content = new Row(gap: Style?.Gap ?? slot?.Gap ?? own.Gap ?? 0) { Main = MainAlign.Center, Height = SizeValue.Fill };
        // The check takes the avatar's place, as Flutter's FilterChip draws it.
        var looked = lead ?? new PartStyle();
        var leading = Kind == ChipKind.Filter && Selected
            ? new Icon(Icons.Check, drawn.Content?.IconSize, looked.StatesNothing() ? drawn.Foreground : null)
            : Avatar;
        if (leading is not null)
            content.Add(looked.StatesNothing() ? leading : new Box(looked.ApplyTo(new BoxStyle(), theme, Variant, Disabled), leading));
        content.Add(Child);
        if (Kind == ChipKind.Input && OnRemove != null) content.Add(Removal(theme, floor?.Remove, slot?.Remove));

        var box = new Box(drawn, content);

        // Filter chips toggle; Tags are static annotations; Input chips act through the remove glyph.
        return pressable
            ? new Pressable(box, Disabled ? null : OnPressed)
            {
                // No Label: the chip is named by the words of its child, as both targets name a control that
                // states none (#1607).
                // B8: a filter chip is a TOGGLE button — "Income, filter, selected". A filter chip
                // always carries selection (that is what makes it a filter), so false is the honest
                // answer for an unselected one rather than silence.
                Selected = Selected,
                Disabled = Disabled,
            }
            : box;
    }

    /// <summary>One layer of the look at rest laid over <paramref name="under"/>: its look of the kind, and on a compact
    /// target its compact one over it.</summary>
    private PartStyle? Rest(ChipTheme? layer, PartStyle? under, bool compact)
    {
        var look = PartStyle.Merge(under, layer?.Container?.Of(Kind));
        return compact ? PartStyle.Merge(look, layer?.CompactContainer?.Of(Kind)) : look;
    }

    /// <summary>The input chip's remove glyph: B8's frame draws it a tier below the label, so the name reads first. A look
    /// that states more than an ink and a size draws it in a box of that look.</summary>
    private VisualNode Removal(IAppTheme theme, PartStyle? floor, PartStyle? slot)
    {
        var look = PartStyle.Merge(PartStyle.Merge(floor, slot), Style?.Remove) ?? new PartStyle();
        var onlyInk = (look with { Foreground = null, IconSize = null }).StatesNothing();
        var ink = Disabled ? null : look.Foreground?.Resolve(theme, Variant);
        VisualNode glyph = onlyInk
            ? new Icon(Icons.Close, look.IconSize, ink)
            : new Box(look.ApplyTo(new BoxStyle(), theme, Variant, Disabled), new Icon(Icons.Close, look.IconSize));
        return new Pressable(glyph, Disabled ? null : OnRemove)
        {
            Label = SdkStrings.Remove,
            Disabled = Disabled,
        };
    }
}
