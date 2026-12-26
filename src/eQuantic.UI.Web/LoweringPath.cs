using System.Globalization;

namespace eQuantic.UI.Web;

/// <summary>
/// A node's place in the tree as both producers spell it: the browser's lowering threads it through every node
/// (<c>lowering/walk.ts</c>, its <c>path</c>), and the server's follows the same steps (<see cref="WebLoweringVisitor"/>).
/// Each container names the step to each child by one of these segments, the same one on both sides, so what a
/// node is scoped by is the same on the server's first pass and after hydration, with nothing counted.
/// <para>
/// The cells of a table and of a <c>Navigable</c> grid are what it scopes: two tables that shared a label, two
/// spreadsheets or two unlabelled tables, wrote the same cell ids, and a reader in the second grid heard the first
/// grid's values (#1115).
/// </para>
/// </summary>
internal static class LoweringPath
{
    /// <summary>Where the first tree of a render starts, a page's own.</summary>
    public const string Root = "r0";

    /// <summary>Where tree <paramref name="tree"/> of a render starts: the count both sides keep of a render's trees,
    /// which a component's server data is named by too (<see cref="RenderChannels.NextTree"/>).</summary>
    public static string RootOf(int tree) => "r" + Item(tree);

    /// <summary>The one child of a node that holds one.</summary>
    public const string Child = "0";

    /// <summary>
    /// What a component builds. A component is no place of its own for a scope (<see cref="Scope"/> reads past
    /// this step): the browser mounts a page, and a component a page builds as its whole tree, as roots of their
    /// own, with what they build AT the root, where the server lowers the page as a node of the tree. Inside a
    /// tree the browser still takes the step, because its reconciler names each component by its path.
    /// </summary>
    public const string Built = "~";

    /// <summary>The second child of a node that holds two: a code surface's options, an anchored node's panel.</summary>
    public const string Second = "1";

    /// <summary>The scrim an anchored node draws behind its panel to dismiss it.</summary>
    public const string Scrim = "s";

    /// <summary>The child at <paramref name="index"/> of a list: a flex's, a stack's or a grid's children, a
    /// navigable grid's rows, an adaptive node's arms (compact, medium, expanded).</summary>
    public static string Item(int index) => index.ToString(CultureInfo.InvariantCulture);

    /// <summary>A table's cell, by its key, its position, rather than its index, which the window moves: or, for a
    /// cell with none (a mark), <c>m</c> and its index among the table's cells.</summary>
    public static string Cell(string? key, int index) => key ?? "m" + Item(index);

    /// <summary>A code surface's note at <paramref name="index"/>.</summary>
    public static string Note(int index) => "note/" + Item(index);

    /// <summary>The path one step below <paramref name="parent"/>.</summary>
    public static string Below(string parent, string segment) => parent + "/" + segment;

    /// <summary>
    /// The scope an element's ids are unique in (a table's cells', a panel's): its path, past the steps into what a
    /// component builds (<see cref="Built"/>), hashed with the atomizer's FNV, the same on both sides whether the
    /// browser mounted a component as a root or met it inside the tree. The label was the scope, so two grids of one
    /// label, two spreadsheets or two unlabelled tables shared their cells' ids. A page's first tree is hashed by its
    /// steps alone, and any other with its root before them: the bridges of an escape-hatch page hold the same places
    /// (#2913).
    /// </summary>
    public static string Scope(string path)
    {
        var steps = path.Split('/');
        var root = steps[0] == Root ? "" : steps[0];
        return StyleAtomizer.Hash(root + string.Concat(steps.Skip(1).Where(step => step != Built).Select(step => "/" + step)));
    }
}
