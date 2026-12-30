namespace eQuantic.UI.Primitives;

/// <summary>
/// The theme <see cref="AppThemeExtensions.With"/> answers: the slots and the values it was given laid over the wrapped theme's, and every other member of the
/// theme it wraps, forwarded. Every member is declared here, the interface's defaults included, so the
/// wrapped theme answers each one as it would alone; <c>OverriddenThemeTests</c> fails on a member of
/// <see cref="IAppTheme"/> this class leaves to the interface.
/// </summary>
internal sealed class OverriddenTheme(IAppTheme inner, ControlsTheme? controls, ButtonTheme? button,
    IconButtonTheme? iconButton, InputTheme? input, SelectionControlsTheme? selectionControls, SegmentedTheme? segmented,
    ChipTheme? chip, ModalTheme? modal, MenuTheme? menu, NoticeTheme? notice, ProgressTheme? progress, CardTheme? card,
    NavigationTheme? navigation, ListTheme? list, TableTheme? table, BadgeTheme? badge, CalendarTheme? calendar,
    MarkdownTheme? markdown, SortableTheme? sortable, SpaceScale? spacing, MotionRoles? motion,
    IReadOnlyList<object>? values) : IAppTheme
{
    /// <summary>The theme this one lays its slots and values over.</summary>
    internal IAppTheme Inner => inner;

    public ColorToken Background => inner.Background;
    public ColorToken Surface => inner.Surface;
    public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
    public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
    public ColorToken Border => inner.Border;
    public ColorToken BorderStrong => inner.BorderStrong;
    public ColorToken TextPrimary => inner.TextPrimary;
    public ColorToken TextSecondary => inner.TextSecondary;
    public ColorToken TextMuted => inner.TextMuted;
    public ColorToken TextInverse => inner.TextInverse;
    public ColorToken FocusRing => inner.FocusRing;
    public ColorToken LinkColor => inner.LinkColor;
    public ColorToken Scrim => inner.Scrim;
    public ColorToken Selection => inner.Selection;
    public ColorToken? OnSelection => inner.OnSelection;
    public ColorToken Placeholder => inner.Placeholder;
    public ColorToken ScrollbarThumb => inner.ScrollbarThumb;
    public ColorToken ScrollbarTrack => inner.ScrollbarTrack;
    public VariantColors Colors(Variant variant) => inner.Colors(variant);
    public TypeStyle Type(TypeRole role) => inner.Type(role);
    public FontFamily? MonoFamily => inner.MonoFamily;
    public FontFamily? TextFamily => inner.TextFamily;
    public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
    public float Shape(ShapeScale scale) => inner.Shape(scale);
    public float DisabledOpacity => inner.DisabledOpacity;
    public DataPalette Data => inner.Data;
    public SheetTheme? Sheet => inner.Sheet;
    // The scale it was given replaces the wrapped theme's whole: a scale is one grid, and no member of it is a default for another.
    public SpaceScale Spacing => spacing ?? inner.Spacing;
    // The roles it was given replace the wrapped theme's whole too: a caller that changes one writes `theme.MotionRoles with { … }`.
    public MotionRoles MotionRoles => motion ?? inner.MotionRoles;
    // A slot it was given is laid over the wrapped theme's, member by member, once.
    public ControlsTheme? Controls => field ??= ControlsTheme.Merge(inner.Controls, controls);
    public ButtonTheme? Button => field ??= ButtonTheme.Merge(inner.Button, button);
    public IconButtonTheme? IconButton => field ??= IconButtonTheme.Merge(inner.IconButton, iconButton);
    public InputTheme? Input => field ??= InputTheme.Merge(inner.Input, input);
    public SelectionControlsTheme? SelectionControls => field ??= SelectionControlsTheme.Merge(inner.SelectionControls, selectionControls);
    public SegmentedTheme? Segmented => field ??= SegmentedTheme.Merge(inner.Segmented, segmented);
    public ChipTheme? Chip => field ??= ChipTheme.Merge(inner.Chip, chip);
    public ModalTheme? Modal => field ??= ModalTheme.Merge(inner.Modal, modal);
    public MenuTheme? Menu => field ??= MenuTheme.Merge(inner.Menu, menu);
    public NoticeTheme? Notice => field ??= NoticeTheme.Merge(inner.Notice, notice);
    public ProgressTheme? Progress => field ??= ProgressTheme.Merge(inner.Progress, progress);
    public CardTheme? Card => field ??= CardTheme.Merge(inner.Card, card);
    public NavigationTheme? Navigation => field ??= NavigationTheme.Merge(inner.Navigation, navigation);
    public ListTheme? List => field ??= ListTheme.Merge(inner.List, list);
    public TableTheme? Table => field ??= TableTheme.Merge(inner.Table, table);
    public BadgeTheme? Badge => field ??= BadgeTheme.Merge(inner.Badge, badge);
    public CalendarTheme? Calendar => field ??= CalendarTheme.Merge(inner.Calendar, calendar);
    public MarkdownTheme? Markdown => field ??= MarkdownTheme.Merge(inner.Markdown, markdown);
    public SortableTheme? Sortable => field ??= SortableTheme.Merge(inner.Sortable, sortable);
    public ColorToken Code(CodeTokenKind kind) => inner.Code(kind);
    // The records it was given laid over the wrapped theme's, each replacing the one of its type, once.
    public ThemeValues Values => field ??= values is null ? inner.Values : inner.Values.With([.. values]);
}
