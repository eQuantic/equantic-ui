using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// The theme the sheet's cross-target scenes wrap themselves in (#989, 7.2): Photon's in everything, with the test
/// face as its text AND its code face, so a browser lays the scenes' text out where Photon's Reference backend does
/// (<see cref="SheetGoldens"/>). A section's theme sets the faces of everything under it, on every target (#2300).
/// <para>
/// The face ships a file the library embeds and declares here, as a library that ships a theme with its own faces does:
/// the page that sets text in it carries its <c>@font-face</c> and no other page of the app does, which is why the file
/// is not under <c>Assets</c>, whose catalog the theme's stylesheet declares on every page.
/// </para>
/// </summary>
public sealed class SheetGoldenTheme : IAppTheme
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;

    /// <summary>The test face: every printable character as wide as Photon's measurer measures it.</summary>
    public static readonly FontFamily Face = new("eQuantic Approximate Face",
        new FontFile("DefaultUIDashboard", "eQuantic.UI.Fonts/ApproximateFace.ttf", 400, 400));

    public FontFamily? TextFamily => Face;
    public FontFamily? MonoFamily => Face;

    public ColorToken Background => Photon.Background;
    public ColorToken Surface => Photon.Surface;
    public ColorToken SurfaceSubtle => Photon.SurfaceSubtle;
    public ColorToken SurfaceHighlight => Photon.SurfaceHighlight;
    public ColorToken Border => Photon.Border;
    public ColorToken BorderStrong => Photon.BorderStrong;
    public ColorToken TextPrimary => Photon.TextPrimary;
    public ColorToken TextSecondary => Photon.TextSecondary;
    public ColorToken TextMuted => Photon.TextMuted;
    public ColorToken TextInverse => Photon.TextInverse;
    public ColorToken FocusRing => Photon.FocusRing;
    public ColorToken LinkColor => Photon.LinkColor;
    public ColorToken Scrim => Photon.Scrim;
    public ColorToken Selection => Photon.Selection;
    public ColorToken? OnSelection => Photon.OnSelection;
    public ColorToken Placeholder => Photon.Placeholder;
    public ColorToken ScrollbarThumb => Photon.ScrollbarThumb;
    public ColorToken ScrollbarTrack => Photon.ScrollbarTrack;
    public float DisabledOpacity => Photon.DisabledOpacity;
    public VariantColors Colors(Variant variant) => Photon.Colors(variant);
    public TypeStyle Type(TypeRole role) => Photon.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => Photon.Elevation(level);
    public float Shape(ShapeScale scale) => Photon.Shape(scale);
    public DataPalette Data => Photon.Data;
    public SheetTheme? Sheet => Photon.Sheet;
    public ControlsTheme? Controls => Photon.Controls;
    public ButtonTheme? Button => Photon.Button;
    public IconButtonTheme? IconButton => Photon.IconButton;
    public InputTheme? Input => Photon.Input;
    public SelectionControlsTheme? SelectionControls => Photon.SelectionControls;
    public SegmentedTheme? Segmented => Photon.Segmented;
    public ChipTheme? Chip => Photon.Chip;
    public ModalTheme? Modal => Photon.Modal;
    public MenuTheme? Menu => Photon.Menu;
    public NoticeTheme? Notice => Photon.Notice;
    public ProgressTheme? Progress => Photon.Progress;
    public CardTheme? Card => Photon.Card;
    public NavigationTheme? Navigation => Photon.Navigation;
    public ListTheme? List => Photon.List;
    public TableTheme? Table => Photon.Table;
    public BadgeTheme? Badge => Photon.Badge;
    public CalendarTheme? Calendar => Photon.Calendar;
    public MarkdownTheme? Markdown => Photon.Markdown;
    public SortableTheme? Sortable => Photon.Sortable;
    public ColorToken Code(CodeTokenKind kind) => Photon.Code(kind);
}
