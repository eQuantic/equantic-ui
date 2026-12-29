namespace eQuantic.UI.Primitives;

/// <summary>
/// The Button's slot (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10): what makes a button look like itself, every member
/// OPTIONAL. A member left null is the next step of the slot order: for a number of the ladder, the button's own
/// <see cref="Controls"/>, then the theme's <see cref="IAppTheme.Controls"/>, then <see cref="Sizing"/>; for the look of
/// each kind and size, the same order with <see cref="Default"/>'s recipes beneath the theme's ladder (#2570). It styles every Button, the ones a Dialog, a Banner, a Pagination and a form
/// build included.
/// <para>
/// A button's kinds are recipes (#2568): <see cref="Container"/> states the look of its container in each
/// <see cref="Variant"/>, at rest and in each state, and <c>Button</c> decides nothing by the variant it is drawn in.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>ButtonThemeData</c> and <c>ButtonStyle</c> on <c>ThemeData</c>:
/// nullable members the widget resolves against its defaults. A slot's fallback there is code that reads the colour scheme
/// where the button is built; here it is <see cref="Default"/>, the same shape as a theme's own recipes, stated in roles.
/// </para>
/// </summary>
public sealed record ButtonTheme
{
    /// <summary>A ladder for buttons alone, ahead of the theme's <see cref="IAppTheme.Controls"/>.</summary>
    public ControlsTheme? Controls { get; init; }

    /// <summary>The width a button never shrinks below (64, spec A12).</summary>
    public float? MinWidth { get; init; }

    /// <summary>
    /// The container's look in each variant: its fill, its outline, its label's ink and type, and what its hover, focus,
    /// press and disabled condition change. <see cref="VariantStyles.All"/> is laid under each variant's own member.
    /// </summary>
    public VariantStyles? Container { get; init; }

    /// <summary>
    /// The look of what leads the label, the leading node or the spinner, in each variant: its ink, its icon size, and
    /// what the button's hover, focus, press and disabled condition change of it (#2602). Where it states nothing, what
    /// leads takes the container's ink, as it did.
    /// </summary>
    public VariantStyles? Icon { get; init; }

    /// <summary>
    /// The SDK's own button: what a theme that states no recipe draws, from that theme's roles. It is Photon's ten kinds
    /// (spec A12) as data, the switch the component used to hold, so a theme that answers no Button slot, which is every
    /// theme an app of the SDK has written, is drawn by the same recipes from its own palette. A slot laid over it
    /// (<see cref="Merge"/>) restates only what it changes.
    /// </summary>
    public static ButtonTheme Default { get; } = Recipes();

    private static ButtonTheme Recipes()
    {
        // The filled kinds: the variant's fill and the ink on it, hovering to the midpoint of the fill and its pressed fill
        // and pressing to the pressed fill.
        var filled = new PartStyle
        {
            Background = ColorRole.Base,
            Hover = new PartDiff { Background = ColorRole.Hover },
            Pressed = new PartDiff { Background = ColorRole.Pressed },
        };
        // The quiet kinds: no fill at rest, and the subtle surface under the pointer and the press.
        var quiet = new PartDiff { Background = ColorRole.SurfaceSubtle };
        return new ButtonTheme
        {
            MinWidth = Sizing.ButtonMinWidth,
            // What each size looks like: the label, semi-bold at 0.1 on a line box of 1.25 and growing to 1.3 (spec A8's
            // 13, 15, 16 and 17, and 12 at the extra small), with the sizes a pointer changes in the compact table, the
            // icon, and the corners as steps of the theme in hand.
            Controls = new ControlsTheme
            {
                Container = SizeStyles.Each(size => new PartStyle
                {
                    Role = TypeRole.Label,
                    Type = Label(size, Density.Comfortable),
                    IconSize = Sizing.Icon(size),
                    Shape = SizeStyles.CornerStep(size),
                }),
                CompactContainer = SizeStyles.Each(size => new PartStyle { Type = Label(size, Density.Compact) }),
            },
            Container = new VariantStyles
            {
                // Every kind's label is the ink on its container.
                All = new PartStyle { Foreground = ColorRole.OnBase },
                Primary = filled,
                Secondary = filled,
                Destructive = filled,
                Success = filled,
                Warning = filled,
                Info = filled,
                Tertiary = filled,
                Outline = new PartStyle
                {
                    Border = new ThemeBorder(1, ColorRole.BorderStrong),
                    Hover = quiet,
                    Pressed = quiet,
                },
                Ghost = new PartStyle { Hover = quiet, Pressed = quiet },
                // Link is an inline-text control: no fill ever, minimal padding (spec A12).
                Link = new PartStyle { Padding = EdgeInsets.Symmetric(6, 0) },
            },
        };
    }

    private static TypeStyle Label(SizeVariant size, Density density) =>
        TypeStyle.OfSize(Sizing.LabelSize(size, density), FontWeight.SemiBold, 0.1f, TypeScaling.Linear(1, 1.3f));

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static ButtonTheme? Merge(ButtonTheme? under, ButtonTheme? over) =>
        under is null ? over : over is null ? under : new ButtonTheme
        {
            Controls = ControlsTheme.Merge(under.Controls, over.Controls),
            MinWidth = over.MinWidth ?? under.MinWidth,
            Container = VariantStyles.Merge(under.Container, over.Container),
            Icon = VariantStyles.Merge(under.Icon, over.Icon),
        };
}
