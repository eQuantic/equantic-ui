using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// A theme that names its own faces and is <paramref name="inner"/> in everything else: the theme a
/// branded section of a screen wraps itself in, <c>new Theme(brand, child)</c> (#2300).
/// <para>
/// <see cref="Section"/> is the one every case places, "Fraunces" for text and "Victor Mono" for
/// code; <see cref="ShippingSection"/> is the same section whose text face ships a file, the test
/// assets' own face, so a page has something to declare. An app theme with other faces, or none, is
/// built with the constructor, per case.
/// </para>
/// </summary>
internal sealed class SubtreeFacesTheme(IAppTheme inner, FontFamily? text, FontFamily? mono) : IAppTheme
{
    /// <summary>The section's text face.</summary>
    public static readonly FontFamily Fraunces = new("Fraunces");

    /// <summary>The section's code face.</summary>
    public static readonly FontFamily VictorMono = new("Victor Mono");

    /// <summary>
    /// "Fraunces" with one file, the test assets' upright face, embedded by the assembly that compiles
    /// this file under <c>eQuantic.UI.Fonts/</c> (the server's tests do): the family is the same file
    /// whatever its name, as <c>FontServingTests</c>' hand-built families are.
    /// </summary>
    public static FontFamily ShippedFraunces { get; } = new("Fraunces",
        new FontFile(typeof(SubtreeFacesTheme).Assembly.GetName().Name!, "eQuantic.UI.Fonts/TestFace-Regular.ttf", 400, 400));

    /// <summary>The section every case places: <paramref name="app"/> with "Fraunces" and "Victor Mono".</summary>
    public static SubtreeFacesTheme Section(IAppTheme app) => new(app, Fraunces, VictorMono);

    /// <summary>The section whose text face ships its file.</summary>
    public static SubtreeFacesTheme ShippingSection(IAppTheme app) => new(app, ShippedFraunces, VictorMono);

    public FontFamily? TextFamily => text;
    public FontFamily? MonoFamily => mono;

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
    public float DisabledOpacity => inner.DisabledOpacity;
    public VariantColors Colors(Variant variant) => inner.Colors(variant);
    public TypeStyle Type(TypeRole role) => inner.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
    public float Shape(ShapeScale scale) => inner.Shape(scale);

    // The members the interface answers by default, forwarded too: the section is the app's theme in everything
    // but its faces, a component's own slot included, as a runtime theme copied with other faces is.
    public ColorToken Selection => inner.Selection;
    public ColorToken? OnSelection => inner.OnSelection;
    public ColorToken Placeholder => inner.Placeholder;
    public ColorToken ScrollbarThumb => inner.ScrollbarThumb;
    public ColorToken ScrollbarTrack => inner.ScrollbarTrack;
    public DataPalette Data => inner.Data;
    public SheetTheme? Sheet => inner.Sheet;
    public SpaceScale Spacing => inner.Spacing;
    public MotionRoles MotionRoles => inner.MotionRoles;
    public ControlsTheme? Controls => inner.Controls;
    public ButtonTheme? Button => inner.Button;
    public ModalTheme? Modal => inner.Modal;
    public MenuTheme? Menu => inner.Menu;
    public NoticeTheme? Notice => inner.Notice;
    public ProgressTheme? Progress => inner.Progress;
    public CardTheme? Card => inner.Card;
    public NavigationTheme? Navigation => inner.Navigation;
    public ListTheme? List => inner.List;
    public TableTheme? Table => inner.Table;
    public BadgeTheme? Badge => inner.Badge;
    public CalendarTheme? Calendar => inner.Calendar;
    public MarkdownTheme? Markdown => inner.Markdown;
    public SortableTheme? Sortable => inner.Sortable;
    public ColorToken Code(CodeTokenKind kind) => inner.Code(kind);
    public IconButtonTheme? IconButton => inner.IconButton;
    public InputTheme? Input => inner.Input;
    public SelectionControlsTheme? SelectionControls => inner.SelectionControls;
    public SegmentedTheme? Segmented => inner.Segmented;
    public ChipTheme? Chip => inner.Chip;
}
