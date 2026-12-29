using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// PhotonTheme with its Border answered by BorderStrong's Standard pair, and no More pair: a theme an app can write
/// and the shipped palette does not hold, where one role's whole value sits inside another role's written colour
/// (#1951, #2009). <see cref="ContrastLevelStylesheetTests"/> reads its roles, and the atomizer's shared fixture
/// (<see cref="StyleAtomizerTests"/>) pins what both atomizers write under it.
/// </summary>
internal sealed class SharedPairTheme(IAppTheme inner) : IAppTheme
{
    public ColorToken Background => inner.Background;
    public ColorToken Surface => inner.Surface;
    public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
    public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
    public ColorToken Border => new(inner.BorderStrong.Light, inner.BorderStrong.Dark);
    public ColorToken BorderStrong => inner.BorderStrong;
    public ColorToken TextPrimary => inner.TextPrimary;
    public ColorToken TextSecondary => inner.TextSecondary;
    public ColorToken TextMuted => inner.TextMuted;
    public ColorToken TextInverse => inner.TextInverse;
    public ColorToken FocusRing => inner.FocusRing;
    public ColorToken LinkColor => inner.LinkColor;
    public ColorToken Scrim => inner.Scrim;
    public ColorToken? OnSelection => inner.OnSelection;
    public FontFamily? MonoFamily => inner.MonoFamily;
    public FontFamily? TextFamily => inner.TextFamily;
    public SheetTheme? Sheet => inner.Sheet;
    public ControlsTheme? Controls => inner.Controls;
    public ButtonTheme? Button => inner.Button;
    public IconButtonTheme? IconButton => inner.IconButton;
    public InputTheme? Input => inner.Input;
    public SelectionControlsTheme? SelectionControls => inner.SelectionControls;
    public SegmentedTheme? Segmented => inner.Segmented;
    public ChipTheme? Chip => inner.Chip;
    public ModalTheme? Modal => inner.Modal;
    public MenuTheme? Menu => inner.Menu;
    public NoticeTheme? Notice => inner.Notice;
    public ProgressTheme? Progress => inner.Progress;
    public CardTheme? Card => inner.Card;
    public ColorToken Code(CodeTokenKind kind) => inner.Code(kind);
    public float DisabledOpacity => inner.DisabledOpacity;
    public VariantColors Colors(Variant variant) => inner.Colors(variant);
    public TypeStyle Type(TypeRole role) => inner.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
    public float Shape(ShapeScale scale) => inner.Shape(scale);
}
