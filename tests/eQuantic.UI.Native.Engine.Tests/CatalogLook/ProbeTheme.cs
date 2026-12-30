using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE THEME THE CENSUS DRAWS WITH (#2567): the SDK's own theme, <see cref="PhotonTheme"/>, in everything but its
/// foundation. Every colour role and every colour of every variant is a colour of <see cref="ProbeColors"/>, which
/// names itself; the type scale, the shape scale, the spacing scale, the motion roles, the elevations and the disabled opacity are Photon's;
/// and every slot is Photon's, so a component takes the path it takes in an app. <see cref="MovedTheme"/> is this theme with slots
/// answering other values: the two differ in slot values alone.
/// <para>
/// It declares every member whose answer the probe changes or a moved theme replaces, and leaves the rest to the
/// interface, as Photon does: <c>ProbeThemeTests</c> holds that Photon leaves each of those to the interface too, so a
/// member Photon starts answering is one this theme starts forwarding, or fails there by name. A record the theme
/// carries in <see cref="Values"/> is handed to the constructor.
/// </para>
/// </summary>
internal class ProbeTheme : IAppTheme
{
    private static readonly IAppTheme Basis = PhotonTheme.Instance;
    private static readonly ProbeColors Palette = ProbeColors.Instance;

    private readonly object[] _values;

    public ProbeTheme(params object[] values) => _values = values;

    public ColorToken Background => Palette.Role(nameof(Background));
    public ColorToken Surface => Palette.Role(nameof(Surface));
    public ColorToken SurfaceSubtle => Palette.Role(nameof(SurfaceSubtle));
    public ColorToken SurfaceHighlight => Palette.Role(nameof(SurfaceHighlight));
    public ColorToken Border => Palette.Role(nameof(Border));
    public ColorToken BorderStrong => Palette.Role(nameof(BorderStrong));
    public ColorToken TextPrimary => Palette.Role(nameof(TextPrimary));
    public ColorToken TextSecondary => Palette.Role(nameof(TextSecondary));
    public ColorToken TextMuted => Palette.Role(nameof(TextMuted));
    public ColorToken TextInverse => Palette.Role(nameof(TextInverse));
    public ColorToken FocusRing => Palette.Role(nameof(FocusRing));
    public ColorToken LinkColor => Palette.Role(nameof(LinkColor));
    public ColorToken Scrim => Palette.Role(nameof(Scrim));

    public VariantColors Colors(Variant variant) => Palette.Variant(variant);
    public ColorToken Code(CodeTokenKind kind) => Palette.Code(kind) ?? CodeInk.Of(this, kind);
    public TypeStyle Type(TypeRole role) => Basis.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => Basis.Elevation(level);
    public float Shape(ShapeScale scale) => Basis.Shape(scale);
    public SpaceScale Spacing => Basis.Spacing;
    public MotionRoles MotionRoles => Basis.MotionRoles;
    public float DisabledOpacity => Basis.DisabledOpacity;

    public virtual ThemeValues Values => Basis.Values.With(_values);

    /// <summary>What a slot answers: the SDK's own, which a moved theme replaces. The slot's name is the property's.</summary>
    protected virtual T? Answer<T>(T? stated, string name) where T : class => stated;

    public SheetTheme? Sheet => Slot(Basis.Sheet);
    public ControlsTheme? Controls => Slot(Basis.Controls);
    public ButtonTheme? Button => Slot(Basis.Button);
    public IconButtonTheme? IconButton => Slot(Basis.IconButton);
    public InputTheme? Input => Slot(Basis.Input);
    public SelectionControlsTheme? SelectionControls => Slot(SelectionAnatomy);
    public SegmentedTheme? Segmented => Slot(Basis.Segmented);
    public ChipTheme? Chip => Slot(Basis.Chip);
    public ModalTheme? Modal => Slot(Basis.Modal);
    public MenuTheme? Menu => Slot(Basis.Menu);
    public NoticeTheme? Notice => Slot(Basis.Notice);
    public ProgressTheme? Progress => Slot(Basis.Progress);
    public CardTheme? Card => Slot(Basis.Card);
    public NavigationTheme? Navigation => Slot(Basis.Navigation);
    public ListTheme? List => Slot(Basis.List);
    public TableTheme? Table => Slot(Basis.Table);
    public BadgeTheme? Badge => Slot(Basis.Badge);
    public CalendarTheme? Calendar => Slot(Basis.Calendar);
    public MarkdownTheme? Markdown => Slot(Basis.Markdown);
    public SortableTheme? Sortable => Slot(Basis.Sortable);

    /// <summary>
    /// Photon's selection controls with the parts a component draws only where a slot states them stated (#2998): the state
    /// layers, the slider's stop and a state of its handle. So the tree under this theme and the one under a moved theme
    /// hold the same nodes, and a value moved on one of those parts is read where it stands.
    /// </summary>
    private static readonly SelectionControlsTheme SelectionAnatomy = SelectionControlsTheme.Merge(Basis.SelectionControls,
        new SelectionControlsTheme
        {
            Checkbox = new() { Rest = new() { StateLayer = Layer } },
            Radio = new() { Rest = new() { StateLayer = Layer } },
            Switch = new() { Rest = new() { StateLayer = Layer } },
            Slider = new() { Handle = new() { Hover = new PartDiff() }, Stop = new() { Width = 4, Height = 4 } },
        })!;

    private static PartStyle Layer => new() { Width = 40, Height = 40 };

    private T? Slot<T>(T? stated, [CallerMemberName] string name = "") where T : class => Answer(stated, name);
}
