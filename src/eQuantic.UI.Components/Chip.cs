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
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2143).</summary>
    public Chip(VisualNode child, ChipKind kind = ChipKind.Filter, bool selected = false,
        Action? onPressed = null, Action? onRemove = null, VisualNode? avatar = null, ChipTheme? style = null,
        Variant variant = Variant.Secondary, bool disabled = false)
    {
        Child = child;
        Avatar = avatar;
        Kind = kind;
        Selected = selected;
        OnPressed = onPressed;
        OnRemove = onRemove;
        Style = style;
        Variant = variant;
        Disabled = disabled;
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
    public bool Disabled { get; }

    /// <summary>Status tint for Tag chips (Subtle pair); ignored by Filter (Primary-driven).</summary>
    public Variant Variant { get; }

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

        // A filter chip toggles: it is pressed, leads with the check while selected, and says which it is.
        var toggles = Kind == ChipKind.Filter;
        var checks = toggles && Selected;
        // What leads the label and what follows it take room of their own, which a look states for its side.
        var leads = checks || Avatar is not null;
        var removable = Kind == ChipKind.Input && OnRemove != null;
        if (leads) laid = Sided(laid, floor?.WithLeading, slot?.WithLeading, Style?.WithLeading, start: true);
        if (removable) laid = Sided(laid, floor?.WithRemove, slot?.WithRemove, Style?.WithRemove, start: false);

        // The box states what a chip is (one line, as tall as its look says or else a small control); the look is laid
        // over it, and states the label's type and ink for whatever the child and the avatar are (#1607).
        var pressable = toggles && OnPressed != null;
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
        if (!pressable) looked = looked with { Hover = null, Focus = null, Pressed = null };
        var leading = checks
            ? new Icon(Icons.Check, drawn.Content?.IconSize, looked.StatesNothing() ? drawn.Foreground : null)
            : Avatar;
        if (leading is not null)
            content.Add(looked.StatesNothing() ? leading : new Box(looked.ApplyTo(new BoxStyle(), theme, Variant, Disabled), leading));
        // An input or a filter chip nobody can press is a plain box: disabled, it is said so as a pressed one is, the whole
        // of it, or its words where the box holds a control of its own. A tag is text, which nothing says is disabled.
        var announced = Disabled && !pressable && Kind != ChipKind.Tag;
        content.Add(announced && removable ? new Pressable(Child, null, disabled: true) : Child);
        if (removable) content.Add(Removal(theme, floor?.Remove, slot?.Remove));

        var box = new Box(drawn, content);

        // Filter chips toggle; Tags are static annotations; Input chips act through the remove glyph.
        return pressable || announced && !removable
            ? new Pressable(box, Disabled ? null : OnPressed,
                // No Label: the chip is named by the words of its child, as both targets name a control that
                // states none (#1607).
                // B8: a filter chip is a TOGGLE button — "Income, filter, selected". A filter chip
                // always carries selection (that is what makes it a filter), so false is the honest
                // answer for an unselected one rather than silence.
                selected: toggles ? Selected : null,
                disabled: Disabled)
            : box;
    }

    /// <summary>One layer of the look at rest laid over <paramref name="under"/>: its look of the kind, and on a compact
    /// target its compact one over it.</summary>
    private PartStyle? Rest(ChipTheme? layer, PartStyle? under, bool compact)
    {
        var look = PartStyle.Merge(under, layer?.Container?.Of(Kind));
        return compact ? PartStyle.Merge(look, layer?.CompactContainer?.Of(Kind)) : look;
    }

    /// <summary>What a condition about one side of the chip lays over <paramref name="under"/>, from the three layers: its
    /// look whole, and of a padding it states that side alone, the start's or the end's.</summary>
    private PartStyle? Sided(PartStyle? under, ChipStyles? floor, ChipStyles? slot, ChipStyles? own, bool start)
    {
        var look = PartStyle.Merge(PartStyle.Merge(floor?.Of(Kind), slot?.Of(Kind)), own?.Of(Kind));
        if (look is null) return under;
        var laid = PartStyle.Merge(under, look with { Padding = null }) ?? new PartStyle();
        if (look.Padding is not { } inset) return laid;
        var around = laid.Padding ?? EdgeInsets.Zero;
        return laid with
        {
            Padding = new EdgeInsets(start ? inset.Start : around.Start, around.Top, start ? around.End : inset.End,
                around.Bottom),
        };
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
        return new Pressable(glyph, Disabled ? null : OnRemove, label: SdkStrings.Remove, disabled: Disabled);
    }
}
