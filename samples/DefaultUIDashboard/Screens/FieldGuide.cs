using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A field guide (#1558): an app bar that collapses into a pinned toolbar over a cover, and the families of its species
/// as sections, each a pinned header over its rows. Scroll it: the cover fades and the title shrinks into the toolbar,
/// which stays at the top with its back button and its search, and each family's header stays under the toolbar until the
/// next family pushes it off.
/// <para>
/// One file, compiled into both samples: the dashboard transpiles it for the browser, where it is the page
/// <c>/field-guide</c>, and PhotonDesktop links it (<c>&lt;Compile Include … Link&gt;</c>) for the Studio's gallery, so
/// the two targets draw one tree and read one set of numbers. Nothing in it names a target: the bar is a
/// <see cref="SliverAppBar"/> with a <see cref="FlexibleSpaceBar"/>, a family a <see cref="SliverMainAxisGroup"/> of a
/// pinned <see cref="SliverPersistentHeader"/> and a <see cref="SliverList"/>, and every extent is the app's statement,
/// so the view builds only the rows in reach.
/// </para>
/// <para>
/// The toolbar's buttons do nothing here: an app navigates back and opens its search where they stand. The tests of
/// what a reader meets read the same constants and names this file declares.
/// </para>
/// </summary>
[Page("/field-guide", Title = "Field guide — eQuantic Console")]
public sealed class FieldGuide : StatelessComponent
{
    /// <summary>The bar's title, the screen's name and its one level-1 heading.</summary>
    public const string Title = "Field guide";

    /// <summary>The back button's accessible name.</summary>
    public const string BackLabel = "Back";

    /// <summary>The search action's accessible name.</summary>
    public const string SearchLabel = "Search";

    /// <summary>The height of the view the guide scrolls in.</summary>
    public const float ViewHeight = 560;

    /// <summary>The bar's height expanded, over its cover; it collapses to the theme's toolbar height.</summary>
    public const float ExpandedHeight = 200;

    /// <summary>A family's header, pinned under the toolbar.</summary>
    public const float HeaderExtent = 40;

    /// <summary>One species' row.</summary>
    public const float RowExtent = 56;

    /// <summary>The families, one section each.</summary>
    public static readonly IReadOnlyList<string> Families = ["Mammals", "Birds", "Reptiles", "Amphibians", "Fishes", "Insects"];

    private static readonly string[][] Common =
    [
        ["Red fox", "Roe deer", "European badger", "Eurasian otter", "Iberian lynx", "Wild boar", "Red squirrel", "Hedgehog"],
        ["Barn owl", "White stork", "Kingfisher", "Golden eagle", "Hoopoe", "Common swift", "Great tit", "Robin"],
        ["Sand lizard", "Grass snake", "Wall lizard", "Slow worm", "Adder", "Marsh turtle", "Ocellated lizard", "Smooth snake"],
        ["Fire salamander", "Common toad", "Tree frog", "Marsh frog", "Alpine newt", "Midwife toad", "Spadefoot", "Pool frog"],
        ["Brown trout", "Atlantic salmon", "European eel", "Perch", "Pike", "Barbel", "Roach", "Grayling"],
        ["Stag beetle", "Swallowtail", "Honey bee", "Dragonfly", "Ladybird", "Glow-worm", "Hornet", "Cricket"],
    ];

    private static readonly string[][] Latin =
    [
        ["Vulpes vulpes", "Capreolus capreolus", "Meles meles", "Lutra lutra", "Lynx pardinus", "Sus scrofa", "Sciurus vulgaris", "Erinaceus europaeus"],
        ["Tyto alba", "Ciconia ciconia", "Alcedo atthis", "Aquila chrysaetos", "Upupa epops", "Apus apus", "Parus major", "Erithacus rubecula"],
        ["Lacerta agilis", "Natrix natrix", "Podarcis muralis", "Anguis fragilis", "Vipera berus", "Emys orbicularis", "Timon lepidus", "Coronella austriaca"],
        ["Salamandra salamandra", "Bufo bufo", "Hyla arborea", "Pelophylax ridibundus", "Ichthyosaura alpestris", "Alytes obstetricans", "Pelobates fuscus", "Pelophylax lessonae"],
        ["Salmo trutta", "Salmo salar", "Anguilla anguilla", "Perca fluviatilis", "Esox lucius", "Barbus barbus", "Rutilus rutilus", "Thymallus thymallus"],
        ["Lucanus cervus", "Papilio machaon", "Apis mellifera", "Anax imperator", "Coccinella septempunctata", "Lampyris noctiluca", "Vespa crabro", "Gryllus campestris"],
    ];

    /// <summary>How many species a family lists.</summary>
    public static int RowsIn(int family) => Common[family].Length;

    /// <summary>The name of a family's species at a row.</summary>
    public static string NameOf(int family, int row) => Common[family][row];

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var primary = theme.Colors(Variant.Primary);

        // The cover: a wash of the brand over the surface, which the bar fades as it collapses. It sits under the title,
        // so it stays pale enough for the title's ink.
        var cover = Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Gradient = new LinearGradient(primary.Subtle, theme.SurfaceSubtle, GradientDirection.ToBottomRight),
        });

        List<Sliver> slivers =
        [
            new SliverAppBar(
                title: Text(Title),
                leading: IconButton(Icon(Icons.ChevronLeft), BackLabel, onPressed: () => { }),
                actions: [IconButton(Icon(Icons.Search), SearchLabel, onPressed: () => { })],
                flexibleSpace: new FlexibleSpaceBar(background: cover),
                expandedHeight: ExpandedHeight,
                pinned: true),
        ];
        for (var family = 0; family < Families.Count; family++)
            slivers.Add(Family(theme, primary, family));

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            MaxWidth = 720,
            Background = theme.Surface,
            BorderWidth = 1,
            BorderColor = theme.Border,
            CornerRadius = new CornerRadii(Radius.Lg),
            Clip = true,
        }, CustomScrollView(slivers, width: SizeValue.Fill, height: SizeValue.Fixed(ViewHeight)));
    }

    /// <summary>One family: its header pinned under the toolbar until the family ends, over its rows.</summary>
    private static Sliver Family(IAppTheme theme, VariantColors primary, int family) =>
        new SliverMainAxisGroup(
        [
            new SliverPersistentHeader(
                Box(new BoxStyle
                {
                    Width = SizeValue.Fill,
                    Height = SizeValue.Fixed(HeaderExtent),
                    Padding = EdgeInsets.Symmetric(Space.S4, 0),
                    // Opaque, so the rows that scroll under the header do not show through it.
                    Background = theme.SurfaceSubtle,
                }, Row(cross: CrossAlign.Center, width: SizeValue.Fill, height: SizeValue.Fill, children: [
                    Text(Families[family], TypeRole.Label, theme.TextSecondary, maxLines: 1, headingLevel: 2),
                ])),
                HeaderExtent,
                pinned: true),
            new SliverList(RowsIn(family), row => SpeciesRow(theme, primary, family, row), itemExtent: RowExtent),
        ]);

    /// <summary>A species: its common name over its Latin one, beside a tinted mark.</summary>
    private static VisualNode SpeciesRow(IAppTheme theme, VariantColors primary, int family, int row) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fixed(RowExtent),
            Padding = EdgeInsets.Symmetric(Space.S4, 0),
        }, Row(gap: Space.S3, cross: CrossAlign.Center, width: SizeValue.Fill, height: SizeValue.Fill, children: [
            Box(new BoxStyle
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadii(6),
                Background = primary.Base,
            }),
            Column(gap: 2, children: [
                Text(NameOf(family, row), TypeRole.BodyM, theme.TextPrimary, maxLines: 1),
                Text(Latin[family][row], TypeRole.Caption, theme.TextSecondary, maxLines: 1),
            ]),
        ]));
}
