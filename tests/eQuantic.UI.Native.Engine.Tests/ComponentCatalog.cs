using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web.Tests;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Every shipped component, DERIVED from the build output rather than listed, and how a plausible instance
/// of each is built. The semantics parity fixture (#339) and the variant matrix (#1247) read the same set,
/// so a component that joins the SDK joins both with no edit to either.
/// </summary>
internal static class ComponentCatalog
{
    /// <summary>Every public, concrete component of every assembly beside the test that references the
    /// vocabulary, in the order of its full name.</summary>
    public static IReadOnlyList<Type> Components { get; } = Derive();

    private static NavItem[] Destinations() =>
        [new(new Icon(Icons.Person), "Profile"), new(new Icon(Icons.Search), "Search"), new(new Icon(Icons.Heart), "Saved")];

    /// <summary>
    /// The components plausible arguments cannot read, and how each is built instead: a navigation refuses
    /// an empty list of destinations, a dialog an empty row of actions, a list beside a detail a list that
    /// builds nothing; and a calendar left without a date shows the month the clock says, so what it reads
    /// would name another month every month; an avatar draws its initials only when it is given a child, and an
    /// empty state's picture, an icon button's icon and a revealed action's icon are nodes (#1613, #2091), which a
    /// plausible node would fill with a word, so each is built with what the pins always showed.
    /// </summary>
    public static IReadOnlyDictionary<Type, Func<VisualNode>> Overrides { get; } = new Dictionary<Type, Func<VisualNode>>
    {
        [typeof(BottomNavigation)] = () => new BottomNavigation(Destinations(), 1, _ => { }),
        [typeof(NavigationRail)] = () => new NavigationRail(Destinations(), 0, _ => { }),
        [typeof(ListDetail)] = () => new ListDetail(() => new Text("Inbox"), () => new Text("Message")),
        [typeof(Dialog)] = () => Page(new Dialog("Sign out?", "You can sign back in anytime.",
            [new DialogAction("Stay", null, Variant.Ghost), new DialogAction("Sign out")])),
        [typeof(Avatar)] = () => new Avatar("x"),
        [typeof(EmptyState)] = () => new EmptyState(new Icon(default(IconGlyph)), "x"),
        [typeof(IconButton)] = () => new IconButton(new Icon(default(IconGlyph)), "x"),
        [typeof(SwipeableRow)] = () => new SwipeableRow(new Text("x"), new Text("x"), new Icon(default(Icons))),
        [typeof(eQuantic.UI.Components.Calendar)] = () => new eQuantic.UI.Components.Calendar(new DateOnly(2026, 7, 17), _ => { }),
        // A scroll view of no slivers draws an empty frame: a list of a fixed extent, then one of an extent by item,
        // each item a box of the extent its list states.
        [typeof(CustomScrollView)] = () => new CustomScrollView(
        [
            new SliverList(3, i => Item($"Inbox {i}", 40), itemExtent: 40),
            new SliverList(3, i => Item($"Archive {i}", ArchiveExtent(i)), itemExtentBuilder: ArchiveExtent),
        ])
        {
            Height = SizeValue.Fixed(240),
        },
        // An empty tree draws nothing to compare: an open folder, a picked file and a closed one.
        [typeof(TreeView)] = () => new TreeView(
        [
            new TreeNode("src", "src")
            {
                Children = [new TreeNode("src/App.cs", "App.cs") { IsLeaf = true }, new TreeNode("src/Ui.cs", "Ui.cs") { IsLeaf = true }],
            },
            new TreeNode("docs", "docs") { Children = [new TreeNode("docs/intro.md", "intro.md") { IsLeaf = true }] },
        ], "src/Ui.cs")
        {
            Label = "Files",
            ExpandedKeys = ["src"],
        },
    };

    /// <summary>A sliver list's item: its words in a box of the extent the list states for it.</summary>
    private static VisualNode Item(string words, float extent) =>
        new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(extent) }, new Text(words));

    private static float ArchiveExtent(int index) => index == 0 ? 56 : 40;

    /// <summary>A layer over the page it opens on, as a dialog is shown.</summary>
    public static VisualNode Page(VisualNode layer)
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Text("Cards", TypeRole.Title));
        page.Add(layer);
        return page;
    }

    /// <summary>
    /// The constructor a component is authored through, its widest (the one its factory mirrors), and
    /// plausible arguments for it; or why there are none.
    /// </summary>
    public static bool TryWidest(Type type, out ConstructorInfo? constructor, out object?[] arguments, out string why)
    {
        constructor = type.GetConstructors().MaxBy(candidate => candidate.GetParameters().Length);
        arguments = [];
        if (constructor is null)
        {
            why = "no public constructor to build it with";
            return false;
        }
        return FactoryArguments.For(constructor.GetParameters(), out arguments, out why);
    }

    private static IReadOnlyList<Type> Derive()
    {
        var vocabulary = typeof(VisualNode).Assembly.GetName().Name;
        var types = new List<Type>();
        foreach (var path in Directory.EnumerateFiles(AppContext.BaseDirectory, "eQuantic.*.dll"))
        {
            if (Path.GetFileNameWithoutExtension(path).EndsWith(".Tests", StringComparison.Ordinal)) continue;
            Assembly assembly;
            try { assembly = Assembly.LoadFrom(path); }
            catch (BadImageFormatException) { continue; }
            catch (FileLoadException) { continue; }
            if (assembly.GetReferencedAssemblies().All(reference => reference.Name != vocabulary)) continue;
            Type[] exported;
            try { exported = assembly.GetExportedTypes(); }
            catch (Exception) { continue; }
            types.AddRange(exported.Where(type => typeof(UiComponent).IsAssignableFrom(type)
                && type is { IsAbstract: false, ContainsGenericParameters: false }));
        }
        return types.Distinct().OrderBy(type => type.FullName, StringComparer.Ordinal).ToList();
    }
}
