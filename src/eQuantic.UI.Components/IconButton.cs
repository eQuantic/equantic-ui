using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's IconButton (spec A13): a square icon control with a REQUIRED accessibility
/// label ("an unlabeled icon button does not compile" — the constructor demands it). Sizes
/// 32/40/48/56 with icons 16/20/24/24 under Photon; hit ≥ 48 always (the Pressable contract).
/// Toggle semantics via <see cref="Selected"/>: the icon swaps to <see cref="SelectedIcon"/>
/// (outline → filled pairs are DISTINCT glyphs, spec A10). Press physics identical to Button.
/// </summary>
public sealed class IconButton : StatelessComponent
{
    /// <summary>
    /// The icon as a NODE, and the ONLY constructor — because the twin is JavaScript.
    ///
    /// <para>
    /// A transpiled component gets ONE JS constructor, so C# overloads do not survive: adding
    /// `IconButton(Icons …)` and `IconButton(IconGlyph …)` produced a twin that still assigned
    /// whatever it was handed straight to its field, the delegation to `new Icon(...)` vanished, and
    /// every caller passing a glyph crashed on `undefined.viewBox` at runtime. `Icon` gets away with
    /// two constructors because its twin is HAND-WRITTEN and takes a `string | IconGlyph` union;
    /// this one is generated from this file.
    /// </para>
    ///
    /// <para>
    /// So the convenience lives one level down, in the GLYPH factories, which is the authoring path
    /// anyway: `Icon(Icons.Close)` for a curated glyph and `Icon(LucideIcons.Power)` for a pack's,
    /// each producing the node this takes — `IconButton(Icon(Icons.Close), "Close")`. There is no
    /// per-pack button factory, and an earlier draft of this comment named one that never existed.
    /// </para>
    /// </summary>
    public IconButton(VisualNode icon, string label, IconButtonKind kind = IconButtonKind.Standard,
        SizeVariant? size = null, Action? onPressed = null, IconButtonTheme? style = null,
        VisualNode? selectedIcon = null, bool disabled = false, bool selected = false)
    {
        Icon = icon;
        SelectedIcon = selectedIcon;
        Label = label;
        Kind = kind;
        Size = size;
        OnPressed = onPressed;
        Style = style;
        Disabled = disabled;
        Selected = selected;
    }

    /// <summary>
    /// What the button shows: <c>Icon(Icons.Close)</c>, <c>Icon(LucideIcons.Power)</c>, or a node of the developer's
    /// own (#2091). It is drawn whole, centred, in a box that states the size step and the tint by kind, selection and
    /// disabled state, so an icon that names neither is drawn at the theme's size in the kind's tint, and one
    /// that names its own keeps it. The button is named by its <see cref="Label"/>, whatever this draws.
    /// </summary>
    public VisualNode Icon { get; }
    public string Label { get; init; }
    public IconButtonKind Kind { get; init; }
    /// <summary>The button's size, or null for the theme's (<see cref="ControlsTheme.DefaultSize"/>), and
    /// <see cref="SizeVariant.Medium"/> where no theme states one.</summary>
    public SizeVariant? Size { get; init; }
    public Action? OnPressed { get; init; }
    public bool Disabled { get; }

    /// <summary>
    /// This button's own style, member by member ahead of the theme's <see cref="IAppTheme.IconButton"/>
    /// slot: a member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public IconButtonTheme? Style { get; init; }

    /// <summary>Toggle state — swaps the icon to <see cref="SelectedIcon"/> and tints Primary.</summary>
    public bool Selected { get; }

    /// <summary>What the button shows while selected, drawn as <see cref="Icon"/> is: the filled counterpart of an
    /// outlined glyph, as outline and filled are distinct glyphs, or a node of the developer's own.</summary>
    public VisualNode? SelectedIcon { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // Four layers of recipes, the nearest last: the SDK's own (where the theme's slot is not it), the theme's control
        // ladder, the theme's IconButton slot and the button's own style; at each, the size's look and then the kind's.
        var slot = theme.IconButton;
        var own = IconButtonTheme.Default;
        var floor = ReferenceEquals(slot, own) ? null : own;
        var ladder = ControlsTheme.Merge(slot?.Controls, Style?.Controls);
        var size = Size ?? ControlMetrics.DefaultSize(context, SizeVariant.Medium, ladder, floor?.Controls);
        var side = ControlMetrics.Height(context, size, ladder, floor?.Controls);
        var outline = ControlMetrics.OutlineWidth(context, size, ladder, floor?.Controls);

        PartStyle? laid = null;
        if (floor is not null) laid = ControlMetrics.Laid(context, size, floor.Controls, laid, floor.Container?.Of(Kind));
        laid = ControlMetrics.Laid(context, size, theme.Controls, laid);
        laid = ControlMetrics.Laid(context, size, slot?.Controls, laid, slot?.Container?.Of(Kind));
        laid = ControlMetrics.Laid(context, size, Style?.Controls, laid, Style?.Container?.Of(Kind));

        // A toggle's condition is laid over the whole look at rest, whichever layer states it. A button that only acts
        // takes neither.
        if (Selected || SelectedIcon is not null)
        {
            if (floor is not null) laid = Toggled(size, floor.Controls, floor, laid);
            laid = Toggled(size, theme.Controls, null, laid);
            laid = Toggled(size, slot?.Controls, slot, laid);
            laid = Toggled(size, Style?.Controls, Style, laid);
        }

        // A glyph has no label: the type a ladder states for one is not the icon button's.
        var look = (laid ?? new PartStyle()) with { Role = null, Type = null };
        if (outline is { } wide) look = look.WithOutlineWidth(wide);
        var built = look.ApplyTo(new BoxStyle { Width = side, Height = side }, theme, Variant.Primary, Disabled);

        // The node is drawn whole: the box around it states the size and the ink an icon that names neither takes
        // (#2091), and the ink a state states.
        var shown = Selected && SelectedIcon is { } selectedIcon ? selectedIcon : Icon;
        var content = new Box(new BoxStyle
        {
            Foreground = built.Foreground,
            Content = built.Content,
            Hover = Ink(built.Hover),
            Focus = Ink(built.Focus),
            Pressed = Ink(built.Pressed),
        }, shown).Centered();

        var box = new Box(built with { Foreground = null, Content = null }, content);

        return new Pressable(box, Disabled ? null : OnPressed,
            disabled: Disabled,
            label: Label,
            // A TOGGLE says so (handoff A13: "role toggle button, announces selected"). The glyph
            // swap and the Primary tint are the whole story for anyone who can see them, and nothing
            // at all for anyone who cannot — `Selected` reached the paint and stopped there.
            // Null when the button does not toggle: "not pressed" on every plain IconButton in an
            // app is noise, and it is a different claim from "toggles, currently off".
            selected: SelectedIcon is null && !Selected ? null : Selected);
    }

    /// <summary>One layer of a toggle's condition laid over <paramref name="under"/>: off, the kind's unselected look; on,
    /// the size's selected look and then the kind's.</summary>
    private PartStyle? Toggled(SizeVariant size, ControlsTheme? ladder, IconButtonTheme? layer, PartStyle? under)
    {
        if (!Selected) return PartStyle.Merge(under, layer?.Unselected?.Of(Kind));
        var sized = PartStyle.Merge(under, ladder?.Selected?.Of(size));
        return PartStyle.Merge(sized, layer?.Selected?.Of(Kind));
    }

    private static StyleDiff? Ink(StyleDiff? state) =>
        state?.Foreground is { } ink ? new StyleDiff { Foreground = ink } : null;
}
