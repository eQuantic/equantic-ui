using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A specimen wall (#2066): a short list of the finds logged last, and under it a wall of six hundred plates that
/// builds only the rows in view. One scroll view of two slivers, a <see cref="SliverList"/> and then a
/// <see cref="SliverGrid"/>, so the wall is many screens long and the page still holds a few dozen tiles.
/// <para>
/// The plates are laid out by <see cref="SliverGridDelegateWithMaxCrossAxisExtent"/>: as many columns as keep each
/// plate no wider than <see cref="MaxPlateWidth"/>, with <see cref="PlateSpacing"/> between them and an aspect ratio of
/// <see cref="PlateAspectRatio"/>. Resize the window and the wall takes the columns its new width allows. The count
/// is the delegate's, in C#, on every target: the browser divides its width among the columns the C# counted.
/// </para>
/// <para>
/// One file, compiled into both samples: the dashboard transpiles it for the browser, where it is the page
/// <c>/specimen-wall</c>, and PhotonDesktop links it (<c>&lt;Compile Include … Link&gt;</c>) for the Studio's gallery, so
/// the two targets draw one tree and read one table, <c>tests/e2e/fixtures/sliver-grid.json</c>. Nothing in it names a
/// target. The table's numbers are this arithmetic, written where a reader meets it.
/// </para>
/// <para>
/// The columns, from <c>max(1, ceil((W + s) / (M + s)))</c> with <c>M</c> = 150 and <c>s</c> = 10, so a column is added
/// each time <c>W</c> passes <c>160 × n − 10</c>: 4 columns up to a width of 630 and 5 from there to 790. A scroller
/// 590 wide holds 4 columns of 140 by 105 points (a stride of 115 across and down), and one 680 wide holds 5 columns
/// of 128 by 96 (a stride of 106 down), each side of the threshold at 630. A scroller of 800, which is what the first
/// frame is built against before the browser has measured anything (the view's cross-axis guess), is 6 columns: 810
/// over 160 is 5.06.
/// </para>
/// </summary>
[Page("/specimen-wall", Title = "Specimen wall — eQuantic Console")]
public sealed class SpecimenWall : StatelessComponent
{
    /// <summary>The page's one level-1 heading.</summary>
    public const string Title = "Specimen wall";

    /// <summary>The height of the view the list and the wall scroll in.</summary>
    public const float ViewHeight = 560;

    /// <summary>How many finds the list holds.</summary>
    public const int RecentCount = 6;

    /// <summary>One find's row: the list is <see cref="RecentCount"/> of them, 336 points.</summary>
    public const float RecentExtent = 56;

    /// <summary>How many plates the wall holds: many screens of any width the page is seen at.</summary>
    public const int PlateCount = 600;

    /// <summary>The widest a plate may be, the delegate's maximum.</summary>
    public const float MaxPlateWidth = 150;

    /// <summary>The points between two plates, across and down.</summary>
    public const float PlateSpacing = 10;

    /// <summary>A plate's width over its height.</summary>
    public const float PlateAspectRatio = 4f / 3;

    /// <summary>The finds the list holds, <see cref="RecentCount"/> of them, newest first.</summary>
    public static readonly IReadOnlyList<string> Finds =
        ["Red fox", "Barn owl", "Fire salamander", "Stag beetle", "Brown trout", "Grass snake"];

    private static readonly string[] Places =
    [
        "Serra da Estrela", "Ria Formosa", "Peneda-Gerês", "Douro valley", "Alentejo plain", "Tagus estuary",
    ];

    private static readonly Variant[] Tints =
        [Variant.Primary, Variant.Secondary, Variant.Success, Variant.Info, Variant.Warning, Variant.Tertiary];

    /// <summary>The words a plate carries, which the tests find it by: the plate's index, from 0.</summary>
    public static string PlateLabel(int index) => $"Plate {index}";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        List<Sliver> slivers =
        [
            new SliverList(RecentCount, row => FindRow(theme, row), itemExtent: RecentExtent),
            new SliverGrid(PlateCount,
                new SliverGridDelegateWithMaxCrossAxisExtent(MaxPlateWidth, mainAxisSpacing: PlateSpacing,
                    crossAxisSpacing: PlateSpacing, childAspectRatio: PlateAspectRatio),
                index => Plate(theme, index)),
        ];

        return Column(gap: Space.S3, children: [
            Column(gap: 2, children: [
                Text(Title, TypeRole.Heading, theme.TextPrimary, maxLines: 1, headingLevel: 1),
                Text("The finds logged last, then a wall of plates that builds only the rows in view.",
                    TypeRole.Caption, theme.TextSecondary),
            ]),
            Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Background = theme.Surface,
                BorderWidth = 1,
                BorderColor = theme.Border,
                CornerRadius = new CornerRadii(Radius.Lg),
                Clip = true,
            }, CustomScrollView(slivers, width: SizeValue.Fill, height: SizeValue.Fixed(ViewHeight))),
        ]);
    }

    /// <summary>A find: its name over the place it was logged, beside a tinted mark.</summary>
    private static VisualNode FindRow(IAppTheme theme, int row) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fixed(RecentExtent),
            Padding = EdgeInsets.Symmetric(Space.S4, 0),
        }, Row(gap: Space.S3, cross: CrossAlign.Center, width: SizeValue.Fill, height: SizeValue.Fill, children: [
            Box(new BoxStyle
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadii(6),
                Background = theme.Colors(Tints[row % Tints.Length]).Base,
            }),
            Column(gap: 2, children: [
                Text(Finds[row], TypeRole.BodyM, theme.TextPrimary, maxLines: 1),
                Text(Places[row], TypeRole.Caption, theme.TextSecondary, maxLines: 1),
            ]),
        ]));

    /// <summary>A plate: a wash of its tint with its label in the corner. The grid fixes its size, so what is inside it
    /// never decides a column's width or a row's height.</summary>
    private static VisualNode Plate(IAppTheme theme, int index)
    {
        var tint = theme.Colors(Tints[index % Tints.Length]);
        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = tint.Subtle,
            CornerRadius = new CornerRadii(Radius.Md),
            Padding = EdgeInsets.All(Space.S2),
        }, Text(PlateLabel(index), TypeRole.Label, tint.OnSubtle, maxLines: 1));
    }
}
