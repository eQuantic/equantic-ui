using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>IconButton kinds (spec A13).</summary>
public enum IconButtonKind : byte
{
    /// <summary>No fill — toolbars and AppBars.</summary>
    Standard = 0,
    /// <summary>Subtle tinted container — emphasized secondary actions.</summary>
    Tonal = 1,
    /// <summary>Primary fill — a compact FAB stand-in only.</summary>
    Filled = 2,
    /// <summary>1dp BorderStrong outline.</summary>
    Outline = 3,
}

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
        var primary = theme.Colors(Variant.Primary);
        // The button's own style over the theme's IconButton slot, then its control ladder, then the
        // component's own (§3.10).
        var slot = IconButtonTheme.Merge(theme.IconButton, Style);
        var size = Size ?? ControlMetrics.DefaultSize(context, SizeVariant.Medium, slot?.Controls);
        var side = ControlMetrics.Height(context, size, slot?.Controls);
        var iconSize = slot?.IconSize?.Of(size) ?? size switch
        {
            SizeVariant.XSmall => IconSize.Sm,
            SizeVariant.Small => IconSize.Sm,
            SizeVariant.Medium => IconSize.Dense,
            SizeVariant.Large => IconSize.Md,
            SizeVariant.XLarge => IconSize.Md,
            _ => throw new ArgumentOutOfRangeException(nameof(Size), size, "A size an icon button has no glyph for."),
        };
        var quietFill = slot?.QuietFill ?? theme.SurfaceSubtle;
        var tonalPress = primary.Pressed.WithOpacity(slot?.TonalPressOpacity ?? 0.24f);

        ColorToken? fill = Kind switch
        {
            IconButtonKind.Tonal => primary.Subtle,
            IconButtonKind.Filled => primary.Base,
            _ => null,
        };
        var tint = Kind switch
        {
            IconButtonKind.Filled => primary.OnBase,
            IconButtonKind.Tonal => primary.OnSubtle,
            _ => Selected ? primary.Base : slot?.GlyphColor ?? theme.TextSecondary,
        };
        if (Disabled)
        {
            var opacity = theme.DisabledOpacity;
            if (fill is { } filled) fill = filled.WithOpacity(opacity);
            tint = tint.WithOpacity(opacity);
        }

        // The node is drawn whole: the box around it states the size and the tint an icon that names neither takes
        // (#2091). It used to be taken apart for its glyph, and its own size, colour and label were thrown away.
        var shown = Selected && SelectedIcon is { } selectedIcon ? selectedIcon : Icon;
        var content = new Box(new BoxStyle
        {
            Foreground = tint,
            Content = new ContentStyle { IconSize = iconSize },
        }, shown).Centered();

        ColorToken? pressedFill = Kind switch
        {
            IconButtonKind.Filled => primary.Pressed,
            IconButtonKind.Tonal => tonalPress,
            _ => quietFill,
        };

        // Hover per kind (A13, §10): the quiet kinds sit on SurfaceSubtle; Tonal/Filled on the
        // midpoint of their own fill → pressed pair. Pointer-only on both realizers.
        var hoverFill = Kind switch
        {
            IconButtonKind.Filled => primary.Hover,
            IconButtonKind.Tonal => primary.Subtle.MidpointWith(tonalPress),
            _ => quietFill,
        };

        var box = new Box(new BoxStyle
        {
            Width = side,
            Height = side,
            Background = fill,
            CornerRadius = new CornerRadii(slot?.Radius ?? theme.Shape(ShapeScale.Full)),
            Border = new Border(Kind == IconButtonKind.Outline ? slot?.OutlineWidth ?? 1f : 0f,
                slot?.OutlineColor ?? theme.BorderStrong),
            Hover = Disabled ? null : new StyleDiff { Background = hoverFill },
            Pressed = Disabled ? null : new StyleDiff { Background = pressedFill },
        }, content);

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
}
