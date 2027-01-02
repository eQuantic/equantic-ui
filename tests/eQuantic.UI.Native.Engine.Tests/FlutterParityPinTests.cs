using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// <c>docs/FLUTTER-PARITY.md</c>, held to the tree. Every row of that document claims something
/// about this SDK, and a document full of claims nobody checks is the arrangement this repo has
/// already retired once — the design handoff drifted in both directions for exactly that reason.
///
/// <para>
/// So each row carries a verdict and each verdict is an assertion. SAME, DIFFERENT and PARTIAL say
/// "we have this", and the probe must find it. GAP says "we do not", and the probe must NOT — a
/// baseline that may only shrink, so closing a gap fails this test and makes someone update the
/// row rather than leaving the document claiming an absence that ended.
/// </para>
///
/// <para>
/// And every row must HAVE a probe. That is the half that keeps the document honest as it grows: a
/// claim added without one fails here, so the audit cannot quietly gain unverified prose.
/// </para>
/// </summary>
public class FlutterParityPinTests
{
    // ---- the document ----------------------------------------------------------------------------

    private sealed record Row(string Feature, string Verdict, int Line);

    private static readonly IReadOnlyList<Row> Rows = ReadRows();

    private static IReadOnlyList<Row> ReadRows()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !File.Exists(Path.Combine(here.FullName, "docs", "FLUTTER-PARITY.md")))
            here = here.Parent;
        here.Should().NotBeNull("the audit is the subject of this suite — a missing file is a failure");

        var rows = new List<Row>();
        var lines = File.ReadAllLines(Path.Combine(here!.FullName, "docs", "FLUTTER-PARITY.md"));
        for (var i = 0; i < lines.Length; i++)
        {
            var cells = lines[i].Split('|');
            // A data row: leading pipe, three cells, and a bolded verdict in the third.
            if (cells.Length < 5 || !lines[i].StartsWith('|')) continue;
            var verdict = Regex.Match(cells[3], @"\*\*(SAME|DIFFERENT|PARTIAL|GAP)");
            if (!verdict.Success) continue;
            rows.Add(new Row(Key(cells[1]), verdict.Groups[1].Value, i + 1));
        }
        return rows;
    }

    /// <summary>The row's identity: its first backticked symbol, else its first three words. Stable
    /// enough to key on, and brittle in the direction that helps — reword the claim and the pin asks
    /// to be revisited with it.</summary>
    private static string Key(string cell)
    {
        var tick = Regex.Match(cell, "`([^`]+)`");
        if (tick.Success) return tick.Groups[1].Value.Trim();
        var words = cell.Trim().Trim('"').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Take(3));
    }

    // ---- the tree --------------------------------------------------------------------------------

    private static readonly Assembly[] Surface =
    [
        typeof(VisualNode).Assembly,                    // Primitives — the vocabulary
        typeof(eQuantic.UI.Code.CodeEditorController).Assembly, // Code — the code editing engine
        typeof(eQuantic.UI.Sheet.SheetController).Assembly, // Sheet — the spreadsheet engine
        typeof(eQuantic.UI.Components.Button).Assembly, // the component library
        typeof(LayoutNode).Assembly,                    // Native.Framework — layout
        typeof(PhotonHost).Assembly,                    // Native.Components — realizer, semantics
    ];

    /// <summary>
    /// The web realizer's own CODE, comments stripped, for the half of a row that is about what a
    /// file does rather than what a type is.
    /// <para>
    /// The comments have to go, and the first version of this probe proved why by failing on one:
    /// the realizer mentions `SemanticRole.Image` in a note about the a11y pass, and a mention is
    /// not a use — which is the same distinction the coverage pin learned when its matcher read a
    /// whole file instead of a method body. That note is still there, in the graphics family now.
    /// </para>
    /// </summary>
    private static string WebRealizerCode() => WithoutComments(WebRealizerSource());

    private static string WithoutComments(string source) =>
        Regex.Replace(Regex.Replace(source, @"/\*.*?\*/", "", RegexOptions.Singleline), @"//[^\n]*", "");

    /// <summary>
    /// THE WHOLE REALIZER, not one file of it — every <c>.cs</c> in <c>eQuantic.UI.Web</c>.
    /// <para>
    /// It read <c>WebRealizer.cs</c> alone until the dispatch moved into <c>WebLoweringVisitor</c>,
    /// and that move is what showed the shape of the bug: the probe went on passing while the code
    /// it was meant to watch had left the file, so a lowering that started producing
    /// <see cref="SemanticRole"/> would have kept this row green. A guard narrowed by a file move
    /// is worse than no guard, because it still reports.
    /// </para>
    /// <para>
    /// So it reads the PROJECT. There is no file name here for the next split to invalidate, and
    /// the assertion means what it says: no code in the web realizer produces semantics.
    /// </para>
    /// </summary>
    private static string WebRealizerSource() => ProjectSource("eQuantic.UI.Web", atLeast: 11,
        because: "the realizer is many files; a probe that found one or none would assert about nothing");

    /// <summary>A module of the runtime's TypeScript, which the row about the browser's lowering reads, since the
    /// browser's half of the realizer is not an assembly this suite can load.</summary>
    private static string RuntimeModule(string relativePath)
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Runtime")))
            here = here.Parent;
        here.Should().NotBeNull("the probe reads the runtime's source, so it has to find the tree");
        return File.ReadAllText(Path.Combine(here!.FullName, "src", "eQuantic.UI.Runtime", "src", relativePath));
    }

    /// <summary>Every <c>.cs</c> of one project under <c>src/</c>, in a stable order.</summary>
    private static string ProjectSource(string project, int atLeast, string because)
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", project)))
            here = here.Parent;
        here.Should().NotBeNull("the probe reads {0}'s source, so it has to find the tree", project);

        var folder = Path.Combine(here!.FullName, "src", project);
        var files = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        files.Should().HaveCountGreaterThanOrEqualTo(atLeast, because);
        return string.Join("\n", files.Select(File.ReadAllText));
    }

    /// <summary>
    /// The iOS shell's CODE, comments stripped and read once. It targets <c>net10.0-ios</c>, which
    /// this suite cannot load, so the row about its life cycle reads what the shell declares instead.
    /// </summary>
    private static readonly Lazy<string> IosShellCode = new(() => WithoutComments(
        ProjectSource("eQuantic.UI.Native.Shell.iOS", atLeast: 5,
            because: "the shell is several files; a probe that found one would assert about little")));

    /// <summary>The macOS shell's CODE, comments stripped and read once, for the same reason: its notifications are
    /// named in strings, which a probe of the public surface cannot see.</summary>
    private static readonly Lazy<string> MacShellCode = new(() => WithoutComments(
        ProjectSource("eQuantic.UI.Native.Shell.MacOS", atLeast: 5,
            because: "the shell is several files; a probe that found one would assert about little")));

    /// <summary>The Android shell's CODE, comments stripped and read once, for the same reason.</summary>
    private static readonly Lazy<string> AndroidShellCode = new(() => WithoutComments(
        ProjectSource("eQuantic.UI.Native.Shell.Android", atLeast: 5,
            because: "the shell is several files; a probe that found one would assert about little")));

    private static Type? Find(string name) => Surface
        .SelectMany(a => a.GetExportedTypes())
        .FirstOrDefault(t => t.Name == name || t.Name == name + "Attribute");

    private static bool Has(string type) => Find(type) is not null;

    /// <summary>
    /// A member a CONSUMER can reach: public, or protected and therefore reachable by the subclass
    /// they write. Private is excluded deliberately — this file claims capabilities, and a probe
    /// satisfied by an implementation detail is a claim that passes for the wrong reason.
    /// </summary>
    private static bool HasMember(string type, string member) =>
        Find(type) is { } t && t.GetMember(member,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            .Any(Reachable);

    private static bool Reachable(MemberInfo member) => member switch
    {
        MethodBase method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly,
        PropertyInfo property => property.GetMethod is { } getter
            && (getter.IsPublic || getter.IsFamily || getter.IsFamilyOrAssembly),
        FieldInfo field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly,
        _ => true,
    };

    /// <summary>NOTHING in the public surface answers to this name — the shape a GAP takes.</summary>
    private static bool Nothing(params string[] names) => names.All(n => !Has(n));

    /// <summary>
    /// How many concrete nodes sit under a shape. A probe that only asks whether the BASE exists
    /// stays green while a wrapper is declared straight under <c>VisualNode</c> — and that wrapper
    /// then misses the arms written over the shape and falls to the wrong default, which is the
    /// exact failure the base was introduced to end.
    /// </summary>
    private static int Descendants(string baseType) => Find(baseType) is { } shape
        ? Surface.SelectMany(a => a.GetExportedTypes())
            .Count(t => t is { IsAbstract: false } && shape.IsAssignableFrom(t))
        : 0;

    /// <summary>
    /// Does this node wrap EXACTLY ONE REQUIRED child — the shape's own definition, read off the
    /// type rather than off a list someone keeps up to date. <c>Box</c> answers no: its child is
    /// nullable, which is the stated reason the base does not claim it.
    /// </summary>
    private static bool WrapsOneRequiredChild(Type node) =>
        node.GetProperty("Child", BindingFlags.Public | BindingFlags.Instance) is { } child
        && child.PropertyType == typeof(VisualNode)
        && new NullabilityInfoContext().Create(child).ReadState == NullabilityState.NotNull;

    /// <summary>
    /// The INVARIANT, not the tally. A count stays green under a swap — move one wrapper back under
    /// <c>VisualNode</c> and put any other node under the base, and twenty is still twenty while the
    /// moved one misses every arm written over the shape. This asks the thing the shape means
    /// instead: a node that wraps one required child IS a <see cref="SingleChildNode"/>, so neither
    /// half of that swap survives.
    /// <para>
    /// Scoped to the VOCABULARY's own assembly, which is not decoration: written over the whole
    /// surface it failed on <c>Card</c>, <c>PullToRefresh</c>, <c>SwipeableRow</c> and
    /// <c>Tooltip</c> — components that take a <c>Child</c> and are <c>StatelessComponent</c>s, so
    /// they reach the layout engine by BUILDING rather than by being a shape. The shapes partition
    /// the vocabulary; the component library is not theirs to partition.
    /// </para>
    /// </summary>
    private static bool EveryOneChildNodeIsA(string baseType) => Find(baseType) is { } shape
        && typeof(VisualNode).Assembly.GetExportedTypes()
            .Where(t => t is { IsAbstract: false } && typeof(VisualNode).IsAssignableFrom(t))
            // A Theme holds a required child too, and is no wrapper: it is a value for a subtree,
            // which the visitor answers once as its family, InheritedComponent, as it does a component.
            .Where(t => !typeof(InheritedComponent).IsAssignableFrom(t))
            .Where(WrapsOneRequiredChild)
            .All(shape.IsAssignableFrom);

    // ---- what each row claims ---------------------------------------------------------------------

    private static readonly Dictionary<string, Func<bool>> Probes = new()
    {
        // 1 — trees and lifecycle
        ["Widget"] = () => Has("VisualNode") && !HasMember("VisualNode", "Parent"),
        ["StatelessWidget"] = () => Has("StatelessComponent"),
        ["StatefulWidget"] = () => HasMember("StatefulComponent", "SetState"),
        ["initState"] = () => HasMember("StatefulComponent", "OnMount"),
        ["dispose"] = () => HasMember("StatefulComponent", "OnUnmount"),
        ["didUpdateWidget"] = () => HasMember("UiComponent", "AdoptConfig"),
        ["didChangeDependencies"] = () => Nothing("DependencyScope", "InheritedScope"),
        ["InheritedWidget"] = () => HasMember("UiComponent", "GetService"),
        // PARTIAL: the engine is there; the context is not yet the element (E5), which is what a
        // probe for `BuildContext` would claim.
        ["Element"] = () => Has("Element") && Has("ComponentElement") && Has("NodeElement")
            && HasMember("BuildOwner", "Build") && Nothing("BuildContext"),
        ["RenderObject"] = () => HasMember("LayoutNode", "Parent"),
        ["parentData"] = () => !HasMember("LayoutNode", "ParentData") && HasMember("LayoutNode", "Bounds"),
        // The contract is Flutter's, run in the scroll view's build: the geometry names what a sliver builds (#2065).
        ["RenderSliver"] = () => HasMember("Sliver", "Layout") && HasMember("Sliver", "Build")
            && HasMember("SliverConstraints", "ScrollOffset") && HasMember("SliverConstraints", "RemainingCacheExtent")
            && HasMember("SliverConstraints", "CacheExtent")
            && HasMember("SliverGeometry", "ScrollExtent") && HasMember("SliverGeometry", "FirstBuilt")
            // Flutter's overlap and obstruction, and the context a sliver reads beside its constraints (#1558).
            && HasMember("SliverConstraints", "Overlap") && HasMember("SliverGeometry", "MaxScrollObstructionExtent")
            && HasMember("SliverContext", "Theme")
            // Flutter's crossAxisExtent, which a grid counts its columns in (#2066).
            && HasMember("SliverConstraints", "CrossAxisExtent"),
        ["CustomScrollView"] = () => HasMember("CustomScrollView", "Slivers") && HasMember("CustomScrollView", "CacheExtent"),
        // DIFFERENT: an alignment for each axis, the least move being the default (#676).
        ["Scrollable.ensureVisible"] = () => HasMember("GlobalKey", "EnsureVisible") && HasMember("ScrollAlignment", "Nearest")
            && HasMember("BuildOwner", "TakeReveals"),
        // PARTIAL: an extent the app states, never one a child measures.
        ["SliverList"] = () => HasMember("SliverList", "ItemExtent") && HasMember("SliverList", "ItemExtentBuilder"),
        // DIFFERENT: the extents are parameters and the look is declared, so there is no delegate and no builder of
        // the shrink offset to find (#1558).
        ["SliverPersistentHeader"] = () => Find("SliverPersistentHeader") is { } header && Find("Sliver")!.IsAssignableFrom(header)
            && HasMember("SliverPersistentHeader", "MaxExtent") && HasMember("SliverPersistentHeader", "MinExtent")
            && HasMember("SliverPersistentHeader", "Pinned")
            && HasMember("BoxStyle", "Collapsed") && HasMember("Pinned", "CollapseExtent")
            && Nothing("SliverPersistentHeaderDelegate"),
        // PARTIAL: the collapse is there, floating and snap are not (#2158, #2159).
        ["SliverAppBar"] = () => Find("SliverAppBar") is { } bar && Find("Sliver")!.IsAssignableFrom(bar)
            && HasMember("SliverAppBar", "ExpandedHeight") && HasMember("SliverAppBar", "Pinned")
            && HasMember("SliverAppBar", "FlexibleSpace") && HasMember("SliverAppBar", "Title")
            && HasMember("FlexibleSpaceBar", "Background") && HasMember("FlexibleSpaceBar", "CollapseMode")
            && HasMember("FlexibleSpaceBar", "ExpandedTitleScale")
            && Has("CollapseMode") && Enum.GetNames(Find("CollapseMode")!).SequenceEqual(["Parallax", "Pin", "None"])
            && !HasMember("SliverAppBar", "Floating") && !HasMember("SliverAppBar", "Snap"),
        // SAME, run in the build and windowed by rows: the delegate answers the layout, the builder the tiles (#2066).
        ["SliverGrid"] = () => Find("SliverGrid") is { } grid && Find("Sliver")!.IsAssignableFrom(grid)
            && HasMember("SliverGrid", "Count") && HasMember("SliverGrid", "GridDelegate")
            && HasMember("SliverGrid", "ItemBuilder") && HasMember("SliverGridDelegate", "GetLayout")
            && HasMember("SliverGridLayout", "CrossAxisCount") && HasMember("SliverGridLayout", "MainAxisStride"),
        ["SliverGridDelegateWithFixedCrossAxisCount"] = () => Find("SliverGridDelegateWithFixedCrossAxisCount") is { } fixedCount
            && Find("SliverGridDelegate")!.IsAssignableFrom(fixedCount)
            && HasMember("SliverGridDelegateWithFixedCrossAxisCount", "CrossAxisCount")
            && HasMember("SliverGridDelegateWithFixedCrossAxisCount", "ChildAspectRatio")
            && HasMember("SliverGridDelegateWithFixedCrossAxisCount", "MainAxisExtent"),
        ["SliverMainAxisGroup"] = () => Find("SliverMainAxisGroup") is { } group && Find("Sliver")!.IsAssignableFrom(group)
            && HasMember("SliverMainAxisGroup", "Slivers"),
        // A box measured where it stands (#2067): the adapter, what the view keeps of it, and the node that measures it.
        ["SliverToBoxAdapter"] = () => Find("SliverToBoxAdapter") is { } adapter && Find("Sliver")!.IsAssignableFrom(adapter)
            && HasMember("SliverToBoxAdapter", "Child") && HasMember("SliverContext", "MeasuredExtent")
            && HasMember("SliverContext", "Measure") && HasMember("SliverContext", "At"),
        // DIFFERENT: the node hands over the size, the first one included, where Flutter's notifier says only that
        // something changed.
        ["SizeChangedLayoutNotifier"] = () => typeof(Measured).Assembly == typeof(VisualNode).Assembly
            && typeof(Measured).GetProperty("OnChanged")?.PropertyType == typeof(Action<Size>)
            && Nothing("SizeChangedLayoutNotifier"),
        // DIFFERENT: a running total on the scroll view, where Flutter's sliver answers a step in its geometry.
        ["scrollOffsetCorrection"] = () => HasMember("ScrollView", "OffsetCorrection")
            && !HasMember("SliverGeometry", "ScrollOffsetCorrection"),
        // Two axes, one viewport: the pinned bands are its own, and the scroll it carries is written
        // once for both targets.
        ["ReorderableListView"] = () => HasMember("Sortable", "OnDropped") && HasMember("Sortable", "Accepts")
            && HasMember("Sortable", "OnHovered") && HasMember("Sortable", "Group") && Has("SortableItem")
            && HasMember("SortDrop", "Into") && HasMember("Sortable", "Indent") && HasMember("SortDrop", "Depth"),
        // A block carried over a free surface lands in the zone's own coordinates, snapped to its steps (#2117).
        ["Draggable<T>"] = () => HasMember("DropZone", "OnDropped") && HasMember("DropZone", "Accepts")
            && HasMember("DropZone", "OnHovered") && HasMember("DropZone", "Step") && HasMember("DropZone", "Describes")
            && Has("DragItem") && HasMember("ZoneDrop", "Position") && HasMember("ZoneDrop", "Pointer"),
        // The table composes the vocabulary's nodes to move and size its columns, which Flutter's leaves to the app.
        ["DataTable"] = () => HasMember("DataTable", "ColumnOrder") && HasMember("DataTable", "OnColumnsReordered")
            && HasMember("DataTable", "OnColumnResized") && HasMember("DataColumn", "MinWidth")
            && HasMember("DataColumn", "MaxWidth") && HasMember("SortableItem", "Name"),
        ["TreeSliver"] = () => HasMember("TreeView", "LoadChildren") && HasMember("TreeView", "OnToggled")
            && HasMember("TreeNode", "Children") && HasMember("Pressable", "TreePlace")
            && HasMember("Navigable", "OnTextSearch"),
        ["TableViewport"] = () => HasMember("TableViewport", "PinnedRows") && HasMember("TableViewport", "PinnedColumns")
            && Has("ITableScrollModel") && Has("TableScroll") && Nothing("TwoDimensionalScrollView"),
        // PARTIAL: the lowering of a node arrives with its class module, but as a table keyed by the kind, since the
        // vocabulary stays target-neutral and so holds no lowering of its own.
        ["RenderObjectWidget.createRenderObject"] = () => !HasMember("VisualNode", "CreateRenderObject")
            && RuntimeModule("shared/lowering/strategies.ts").Contains("satisfies { [K in NodeKind]: TableEntry<K> }")
            && RuntimeModule("shared/lowering/strategies.ts").Contains("deferredTo('shared/code-surface-node')")
            && RuntimeModule("shared/code-surface-node.ts").Contains("import './lowering/code-surface'"),
        // The shapes, ONE of three named: SingleChildNode holds the forty-four wrappers whose child
        // is required, and FlexNode covers the flex containers only — nothing sits between VisualNode
        // and the four many-child nodes, or between it and the eleven leaves.
        //
        // WHAT GUARDS THE INVARIANT. "The base exists" stays true while a wrapper is declared
        // straight under VisualNode, and that wrapper then misses the arms written over the shape.
        // The COUNT was the first answer and is not enough either: swap a wrapper out for any other
        // node under the base and twenty-one is still twenty-one. So the row asks both — every node
        // that wraps one required child IS one (the rule), and there are forty-four of them (the
        // measurement the audit's row quotes; Box wraps one child too, and its is optional). WrapperNode and ProxyNode stay in the negative set they were in while this row
        // was a GAP — a SECOND wrapper base would change the shape surface just as much as a first.
        ["SingleChildRenderObjectWidget"] = () => EveryOneChildNodeIsA("SingleChildNode")
            && Descendants("SingleChildNode") == 45 && Has("FlexNode")
            && Nothing("MultiChildNode", "LeafNode", "WrapperNode", "ProxyNode"),

        // 2 — layout
        ["Constraints go down,"] = () => Has("LayoutContext"),
        // The author's value, Flutter's shape, in the vocabulary's own assembly where a realizer that has
        // never heard of Photon can hand one over; the engine's record stays the engine's.
        ["BoxConstraints"] = () => typeof(BoxConstraints).Assembly == typeof(VisualNode).Assembly
            && HasMember("BoxConstraints", "Enforce") && HasMember("BoxConstraints", "Loosen")
            && HasMember("BoxConstraints", "Deflate") && HasMember("BoxConstraints", "IsTight"),
        // Geometry is the vocabulary's own, which is the whole claim: the three types ship in the
        // SAME assembly as VisualNode, so a realizer that has never heard of Photon can spell a box.
        // Asserted by ASSEMBLY rather than by name — `Has` would pass on a second copy declared
        // anywhere in the surface, and a second copy is the defect this row exists to have ended.
        ["Rect"] = () => new[] { typeof(Rect), typeof(Point), typeof(Size) }
            .All(t => t.Assembly == typeof(VisualNode).Assembly),
        // One node, tight on both axes: a second one, or a fit to choose, would be Flutter's answer and not this row's.
        ["Expanded"] = () => Has("Flexible") && !Has("Expanded") && !HasMember("Flexible", "Fit"),
        // A node of the vocabulary whose child is what its builder answers for the author's value, and the
        // box that applies a value an author holds.
        ["LayoutBuilder"] = () => typeof(LayoutBuilder).Assembly == typeof(VisualNode).Assembly
            && typeof(LayoutBuilder).GetProperty("Builder")?.PropertyType == typeof(Func<BoxConstraints, VisualNode>)
            && Has("ConstrainedBox"),
        // The nodes and the delegates an app derives, with Flutter's steps (#1556).
        ["CustomMultiChildLayout"] = () => Has("CustomMultiChildLayout") && Has("LayoutId")
            && HasMember("MultiChildLayoutDelegate", "PerformLayout") && HasMember("MultiChildLayoutDelegate", "LayoutChild")
            && HasMember("MultiChildLayoutDelegate", "PositionChild"),
        ["CustomSingleChildLayout"] = () => Has("CustomSingleChildLayout")
            && HasMember("SingleChildLayoutDelegate", "GetConstraintsForChild")
            && HasMember("SingleChildLayoutDelegate", "GetPositionForChild"),
        ["RenderBox"] = () => Nothing("RenderBox"),
        // The painter's own extent is a `Size` now, not two floats — the shape Flutter hands a
        // CustomPainter. The probe named `Width`, so it had to be revisited when that went.
        ["CustomPaint"] = () => Has("Canvas") && HasMember("ICanvasPainter", "Size"),
        ["Canvas"] = () => Nothing("FragmentProgram", "FragmentShader"),
        // The cut is reported (MaxLines exists, MeasuredLine.Ellipsized is written); no neutral type owns the mark.
        ["TextOverflow.ellipsis"] = () => HasMember("Text", "MaxLines") && Nothing("TextOverflow", "TextPainter"),
        ["Transform"] = () => Has("Transform2D") && HasMember("BoxStyle", "Transform")
            && HasMember("StyleDiff", "Transform"),
        ["Align"] = () => HasMember("Positioned", "TopFraction") && HasMember("Positioned", "StartFraction")
            && HasMember("Positioned", "ShiftX") && HasMember("Positioned", "ShiftY"),
        // DIFFERENT: the delegate keeps the maximum its name states where Flutter's count can exceed it by the spacing
        // (#2066), and a non-virtualized Grid's AutoFill bounds the minimum, as CSS does.
        ["SliverGridDelegateWithMaxCrossAxisExtent"] = () => HasMember("GridTrack", "AutoFill")
            && HasMember("GridTrack", "Repeats")
            && Find("SliverGridDelegateWithMaxCrossAxisExtent") is { } maxExtent
            && Find("SliverGridDelegate")!.IsAssignableFrom(maxExtent)
            && HasMember("SliverGridDelegateWithMaxCrossAxisExtent", "MaxCrossAxisExtent")
            && HasMember("SliverGridDelegateWithMaxCrossAxisExtent", "ChildAspectRatio")
            && HasMember("SliverGridDelegateWithMaxCrossAxisExtent", "MainAxisExtent"),
        ["Image"] = () => HasMember("Image", "HeightAt") && HasMember("Image", "AspectRatio") && HasMember("ImageSource", "Aspect"),
        ["AspectRatio"] = () => HasMember("Image", "AspectRatio") && HasMember("BoxStyle", "AspectRatio"),
        ["ResizeImage"] = () => !Has("ResizeImage") && !HasMember("Image", "CacheWidth") && !HasMember("Image", "DecodeWidth"),
        // Photon's alone, for a browser keeps its own, and with no limit an app sets (#3421).
        ["ImageCache"] = () => HasMember("DecodedImageCache", "Clear") && !HasMember("DecodedImageCache", "MaximumSizeBytes")
            && !HasMember("PhotonHost", "ImageBudget"),
        ["SvgPicture"] = () => HasMember("Drawing", "Aspect") && HasMember("Drawing", "HeightAt"),
        ["Gradient"] = () => HasMember("BoxStyle", "Background") && HasMember("Brush", "Linear") && HasMember("Brush", "Radial")
            && HasMember("Brush", "Layered") && HasMember("LinearGradient", "Line") && HasMember("RadialGradient", "Extent")
            && HasMember("GradientStop", "Offset") && Nothing("SweepGradient", "TileMode", "GradientTransform"),
        ["DecorationImage"] = () => HasMember("BoxStyle", "Background") && Has("Brush") && Has("DrawingPattern") && Has("ImagePattern")
            && HasMember("ArtworkPattern", "Anchor") && HasMember("ArtworkPattern", "HorizontalRepeat")
            && HasMember("Pattern", "Attachment") && HasMember("DrawingPattern", "Opacity"),
        ["boxShadow"] = () => HasMember("BoxStyle", "Shadows") && HasMember("ShadowSpec", "Inner")
            && HasMember("ShadowSpec", "Spread") && HasMember("IAppTheme", "Elevation"),
        ["Border"] = () => HasMember("BoxStyle", "Border") && HasMember("Border", "Align") && HasMember("Border", "Overlay")
            && HasMember("BorderSide", "Line") && Has("BorderAlign") && Has("BorderLine"),
        ["ShaderMask"] = () => HasMember("OpacityMask", "Gradient") && Has("LinearOpacityGradient")
            && Has("RadialOpacityGradient") && Has("RadialExtent") && HasMember("OpacityStop", "Opacity"),
        ["WidgetStateProperty"] = () => HasMember("BoxStyle", "Hover") && HasMember("BoxStyle", "Focus")
            && HasMember("BoxStyle", "Pressed")
            && HasMember("StyleDiff", "Shadows") && HasMember("StyleDiff", "Transform"),

        // 3 — state
        // A SetState reaches the host through the owner of its tree, never through an event on the
        // instance (#935 was one such event, subscribed again every frame).
        ["setState"] = () => HasMember("StatefulComponent", "SetState") && HasMember("BuildOwner", "BuildRequested")
            && !HasMember("StatefulComponent", "StateInvalidated"),
        ["ValueNotifier"] = () => Nothing("ValueNotifier", "ValueListenableBuilder"),
        ["ChangeNotifier"] = () => Nothing("ChangeNotifier", "ListenableBuilder"),
        ["InheritedNotifier"] = () => Nothing("InheritedNotifier"),
        ["FutureBuilder"] = () => Has("IServerPrefetch") && Nothing("FutureBuilder", "StreamBuilder"),

        // 4 — animation
        ["AnimationController"] = () => Has("IFrameTicker") && Has("LoopMotion") && Has("Presence"),
        ["Tween"] = () => Nothing("Tween", "ColorTween"),
        ["Curves"] = () => Has("Curve") && HasMember("Motion", "FastMs"),
        ["AnimatedContainer"] = () => Has("TransitionSpec"),
        // The declarative answer (#1559): a node holding the target, run by a value written once, and no widget to
        // subclass and no controller to drive.
        ["AnimatedBuilder"] = () => typeof(AnimatedBuilder).Assembly == typeof(VisualNode).Assembly
            && typeof(AnimatedBuilder).GetProperty("Builder")?.PropertyType == typeof(Func<double, VisualNode>)
            && HasMember("ValueAnimation", "Retarget") && Nothing("AnimatedWidget", "AnimationController"),
        // A loop that scales and fades, runs in turn by a phase and back and forth, with no controller (#713).
        ["ScaleTransition"] = () => HasMember("LoopEffect", "Scale") && HasMember("LoopEffect", "Fade")
            && HasMember("LoopMotion", "Curve") && HasMember("LoopMotion", "Repeat") && HasMember("LoopMotion", "Phase")
            && Nothing("ScaleTransition", "FadeTransition", "AnimationController"),
        // Flutter's name and its five knobs, and the rules of a flight written once for both targets (#1561).
        ["Hero"] = () => HasMember("Hero", "Tag") && HasMember("Hero", "Motion") && HasMember("Hero", "Path")
            && HasMember("Hero", "Shuttle") && HasMember("Hero", "Placeholder") && HasMember("HeroFlights", "Commit")
            && HasMember("FlightPath", "Arc") && Nothing("SharedElement", "HeroController"),
        ["SpringSimulation"] = () => Has("SpringSpec") && HasMember("Simulation", "Dx") && Has("CurveSimulation")
            && Nothing("SpringSimulation", "FrictionSimulation", "GravitySimulation"),

        // 5 — gestures and focus
        // A wrapper over any node, with Flutter's six callbacks and the behaviour that says where it hears (#1562).
        ["Listener"] = () => HasMember("Listener", "OnPointerDown") && HasMember("Listener", "OnPointerScroll")
            && Has("PointerEvent"),
        ["HitTestBehavior"] = () => Has("HitTestBehavior") && HasMember("Listener", "Behavior"),
        // One arena, written once and transpiled, and the recognizer an app subclasses (#1563).
        ["GestureArena"] = () => Has("GestureArena") && Has("GestureRouter") && Has("IGestureArenaMember"),
        ["GestureDetector"] = () => Has("Pressable") && Has("Draggable") && Has("Hoverable")
            && Has("Adjustable") && Has("Navigable"),
        ["RawGestureDetector"] = () => Has("RawGestureDetector") && Has("GestureRecognizer") && Has("GestureArena")
            && HasMember("RawGestureDetector", "Gestures"),
        ["MenuAnchor"] = () => HasMember("ContextTarget", "OnRequested") && HasMember("ContextRequest", "At")
            && HasMember("Anchored", "At") && Has("ContextMenu"),
        ["FocusNode"] = () => HasMember("FocusManager", "EnterLayer") && Has("FocusNode") && Has("FocusScopeNode")
            && Has("FocusManager") && Has("Focus") && Has("FocusScope") && HasMember("FocusNode", "RequestFocus")
            && HasMember("FocusNode", "NextFocus") && HasMember("FocusScopeNode", "TraversalEdgeBehavior"),
        // The vocabulary's own word, and a realizer that honours it.
        ["InkWell.canRequestFocus"] = () => HasMember("Pressable", "CanRequestFocus")
            && WebRealizerCode().Contains("CanRequestFocus"),
        // What a code surface offers, drawn by the surface itself: no overlay type to follow a field.
        ["RawAutocomplete"] = () => HasMember("CodeSurface", "Options") && HasMember("CodeSurface", "OptionsOrigin")
            && HasMember("CodeSurface", "HighlightedOption") && Nothing("RawAutocomplete", "Autocomplete"),
        ["Shortcuts"] = () => Has("Shortcut") && Has("KeyChord") && HasMember("Shortcut", "FocusScoped"),
        // Both editors' engines own their protocol, and each surface reaches its engine through an
        // interface of the vocabulary; the text field's is still a HOST method.
        ["TextEditingController"] = () => Has("CodeEditorController") && Has("SheetController")
            && HasMember("CodeSurface", "Model") && HasMember("SheetSurface", "Model")
            && Has("ICodeSurfaceModel") && Has("ISheetSurfaceModel")
            && HasMember("PhotonHost", "TextInput"),
        // The phone keyboard's protocol: the state crosses whole, through a session the shells translate.
        ["TextInputClient"] = () => Has("TextEditingValue") && HasMember("PhotonHost", "EditingValue")
            && HasMember("PhotonHost", "UpdateEditingValue") && HasMember("TextInputSession", "Poll"),
        // The host says what the menu offers and each phone's shell opens the system's. The author adds nothing to it, and a
        // `Text` is not selected with a finger (#3432).
        ["TextSelectionGestureDetector"] = () => HasMember("PhotonHost", "TextMenu") && HasMember("PhotonHost", "RunTextCommand")
            && Has("TextCommands")
            && IosShellCode.Value.Contains("UIEditMenuInteraction", StringComparison.Ordinal)
            && AndroidShellCode.Value.Contains("ActionMode", StringComparison.Ordinal)
            && !HasMember("TextEntry", "ContextMenuBuilder") && Nothing("SelectionArea", "Magnifier"),

        // 6 — routing
        ["Navigator.push/pop"] = () => Has("Navigator"),
        ["onGenerateRoute"] = () => Has("Page") && Nothing("RouteFactory"),
        ["RouterDelegate"] = () => Nothing("RouterDelegate", "RouteInformationParser"),
        ["PageRouteBuilder"] = () => Has("Presence"),

        // 7 — interop
        ["MethodChannel"] = () => Has("ICamera") && Has("IBiometrics") && Nothing("MethodChannel"),
        ["dart:ffi"] = () => Nothing("Ffi", "NativeLibrary"),
        ["AndroidView"] = () => Has("WebFrame") && Nothing("PlatformView"),

        // 8 — concurrency
        ["Isolate.spawn"] = () => Nothing("Isolate", "IsolatePort"),
        ["compute()"] = () => Nothing("Compute"),
        ["Marshalling back to"] = () => Has("IUiDispatcher"),

        // 9 — a11y, i18n, platform
        ["Semantics"] = () => Has("SemanticsTree") && Has("SemanticNode"),
        // TWO halves, because the row is half fixed. The types are under the vocabulary now, so
        // every realizer can name them — asserted by ASSEMBLY, like `Rect`. What has not changed is
        // that only ONE realizer produces them: the web still decides the same things inline, and
        // no code in the web realizer mentions `SemanticRole`. The day it does, this fails and
        // the row moves off PARTIAL — which is what the location half did when the move landed.
        // All THREE that moved, including `SemanticCheck` — a location assertion that names two of
        // three leaves the third free to be stale or misplaced with the row still green. Found in
        // review.
        ["SemanticsNode"] = () => new[]
            {
                typeof(SemanticRole), typeof(SemanticCheck), typeof(SemanticNode),
            }.All(t => t.Assembly == typeof(VisualNode).Assembly)
            && !WebRealizerCode().Contains("SemanticRole", StringComparison.Ordinal),
        // TWO halves again. The roles, each cell's role and the grid's own reach both realizers (#1081);
        // what keeps the row PARTIAL is Photon's flat tree, which has no row to hold a cell. The day
        // #1105 nests it, a row role appears and this fails, so the row moves off PARTIAL with it.
        ["SemanticsRole.table"] = () => HasMember("TableViewport", "Role") && HasMember("TableViewCell", "Role")
            && new[] { "Table", "Grid", "Cell", "ColumnHeader", "RowHeader" }
                .All(name => Enum.IsDefined(typeof(SemanticRole), name))
            && !Enum.IsDefined(typeof(SemanticRole), "Row"),
        // A region that changes is drained by the shells, and each one posts it its own platform's way:
        // queued on iOS, a live node whose content changed on Android.
        ["Semantics(liveRegion: true)"] = () => HasMember("PhotonHost", "TakeAnnouncements")
            && HasMember("SheetSurface", "Announcement")
            && IosShellCode.Value.Contains("SpeechAttributeQueueAnnouncement", StringComparison.Ordinal)
            && AndroidShellCode.Value.Contains("LiveRegion", StringComparison.Ordinal),
        ["MergeSemantics"] = () => Has("MergeSemantics") && Has("ExcludeSemantics")
            && WebRealizerCode().Contains("\"aria-labelledby\"", StringComparison.Ordinal),
        // The two parts, the description a stop carries for them, and the web's ids listed on the nameable (#1916).
        ["Semantics(namesRoute: true)"] = () => Has("LabelPart") && Has("DescriptionPart")
            && HasMember("SemanticNode", "Description")
            && WebRealizerCode().Contains("\"aria-describedby\"", StringComparison.Ordinal),
        // A part named by its author: the node, and the web's lowering of it to the role that takes the name it writes
        // (#1935). The lowering is named, since the img role alone is already the graphics'.
        ["Semantics(label:)"] = () => Has("Semantics") && HasMember("Semantics", "Label")
            && WebRealizerCode().Contains("HtmlElement LowerSemantics(Semantics part)", StringComparison.Ordinal)
            && WebRealizerCode().Contains("{ [\"role\"] = \"img\" }", StringComparison.Ordinal),
        ["Localizations"] = () => Has("ICultureController") && Nothing("LocalizationsDelegate"),
        // The enum, the inherited node that sets it for a subtree, and the context member that reads it;
        // the web's half (the shell's dir, the logical CSS) is held by the Web and Server suites (#1568).
        ["TextDirection.ltr/rtl"] = () => Has("TextDirection") && Has("Directionality")
            && HasMember("ComponentContext", "TextDirection"),
        // The glyph's flag, which the web turns under right to left (#1569); Photon draws it unmirrored.
        ["IconData.matchTextDirection"] = () => HasMember("IconGlyph", "MatchTextDirection"),
        // DIFFERENT: the records a theme answers, keyed by type, read typed (#2464).
        ["ThemeExtension<T>"] = () => HasMember("IAppTheme", "Values") && HasMember("ThemeValues", "Get")
            && HasMember("ThemeValues", "Of") && HasMember("AppThemeExtensions", "Value"),
        ["ThemeData"] = () => Has("IAppTheme") && Has("Density") && Nothing("CupertinoThemeData"),
        ["MediaQuery"] = () => Has("SafeArea") && Nothing("MediaQuery"),
        // One record states the person's settings, every member required, and one flag stands for the two Flutter has (#499).
        ["MediaQueryData"] = () => HasMember("SystemSettings", "Mode") && HasMember("SystemSettings", "Contrast")
            && HasMember("SystemSettings", "ReducedMotion") && HasMember("SystemSettings", "TypeScale")
            && HasMember("ComponentContext", "ReducedMotion") && Nothing("MediaQueryData"),
        ["MediaQuery.viewInsets"] = () => HasMember("PhotonHost", "ViewInsets"),
        ["TextField.keyboardType"] = () => HasMember("TextEntry", "Kind") && Has("TextEntryKind")
            && HasMember("TextEntryKind", "SignedNumber") && HasMember("TextEntryKind", "SignedDecimal"),
        ["InputDecorator"] = () => HasMember("BoxStyle", "Populated") && HasMember("PartStyle", "Populated")
            && HasMember("TextEntry", "ReadOnly") && HasMember("ContentStyle", "Caret") && HasMember("StyleDiff", "Type"),
        // DIFFERENT: one number for the height, refused where it hides what is typed, and no least and most (#2836).
        ["TextField.maxLines"] = () => HasMember("TextEntry", "Lines") && HasMember("TextInput", "Lines")
            && HasMember("FormInput", "Lines") && !HasMember("TextEntry", "MinLines"),
        ["InputDecoration.prefixText"] = () => HasMember("TextInput", "Prefix") && HasMember("TextInput", "Suffix")
            && Has("MoneyInput") && Has("NumberInput"),

        // 10 — lifecycle and windows
        // The vocabulary and its walk, reported by every shell (#1566): the Windows window, the Android activity, the
        // iOS scene and the macOS application with its window. The web's twin is held to the walk by
        // app-lifecycle.spec.ts. The two Apple shells are read as code, since the iOS one cannot be loaded here and the
        // macOS one names its notifications in strings: what each reports into, and the callbacks that tell it.
        ["WidgetsBindingObserver"] = () => Has("IAppLifecycle") && HasMember("AppLifecycleRelay", "StepsBetween")
            && typeof(eQuantic.UI.Native.Shell.Windows.PhotonWindow).GetProperty("Lifecycle") is not null
            && AndroidShellCode.Value.Contains("AndroidAppLifecycle.Relay.Report", StringComparison.Ordinal)
            && IosShellCode.Value.Contains("IAppLifecycle>(_ => IosAppLifecycle.Relay)", StringComparison.Ordinal)
            && new[] { "Connected(", "BecameActive(", "WillResignActive(", "EnteredBackground(", "WillEnterForeground(", "Disconnected(" }
                .All(callback => IosShellCode.Value.Contains("IosAppLifecycle.Scenes." + callback, StringComparison.Ordinal))
            && typeof(eQuantic.UI.Native.Shell.MacOS.PhotonWindow).GetProperty("Lifecycle") is not null
            && MacShellCode.Value.Contains("IAppLifecycle>(_ => MacOSAppLifecycle.Relay)", StringComparison.Ordinal)
            && new[]
            {
                "NSApplicationDidBecomeActiveNotification", "NSApplicationDidResignActiveNotification",
                "NSApplicationDidHideNotification", "NSApplicationDidUnhideNotification",
                "NSWindowDidMiniaturizeNotification", "NSWindowDidDeminiaturizeNotification",
                "NSWindowDidChangeOcclusionStateNotification",
                "NSApplicationWillTerminateNotification",
            }.All(name => MacShellCode.Value.Contains("\"" + name + "\"", StringComparison.Ordinal)),
        // One host, no contract between it and the shells, none of Flutter's per-concern bindings.
        ["WidgetsFlutterBinding"] = () => Has("PhotonHost") && Nothing("IPhotonHost",
            "GestureBinding", "SchedulerBinding", "ServicesBinding", "PaintingBinding", "SemanticsBinding",
            "RendererBinding", "WidgetsBinding"),
        ["View"] = () => Has("WindowChrome"),
        ["devicePixelRatio"] = () => Nothing("DevicePixelRatio"),
        // Back runs the Escape binding the open layer declares; no route stack, nothing to veto a pop.
        ["PopScope"] = () => HasMember("PhotonHost", "Back") && HasMember("PhotonHost", "CanGoBack")
            && Nothing("PopScope", "WillPopScope", "BackButtonListener"),
        // The window belongs to a scene delegate, and the app delegate owns none (#796).
        // Counted rather than looked for inside a class body: a brace-bounded match ends at the first
        // initializer and misses a window property declared after it.
        ["FlutterSceneDelegate"] = () =>
            Regex.IsMatch(IosShellCode.Value, @"class\s+PhotonSceneDelegate\s*:\s*(UIKit\.)?UIWindowSceneDelegate\b")
            && Regex.Matches(IosShellCode.Value, @"\bUIWindow\??\s+Window\s*\{").Count == 1
            && !Regex.IsMatch(IosShellCode.Value, @"new\s+(UIKit\.)?UIWindow\s*\(\s*(UIKit\.)?UIScreen\b"),
    };

    // ---- the assertions ---------------------------------------------------------------------------

    [Fact]
    public void TheAuditHasRows_AndThisReadThem()
    {
        Rows.Should().HaveCountGreaterThan(40,
            "a pin that parsed nothing passes for the wrong reason — the audit is ten sections long");
    }

    /// <summary>
    /// The half that keeps the document honest as it GROWS. A row added without a probe is a claim
    /// nobody checks, which is what this instrument exists to make impossible.
    /// </summary>
    [Fact]
    public void EveryRow_IsProbed()
    {
        var unprobed = Rows.Where(r => !Probes.ContainsKey(r.Feature))
            .Select(r => $"line {r.Line}: {r.Feature}")
            .ToArray();

        unprobed.Should().BeEmpty("every claim in FLUTTER-PARITY.md owes a probe:"
            + $"{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", unprobed)}{Environment.NewLine}");
    }

    [Fact]
    public void WhatWeClaimToHave_IsThere()
    {
        var broken = Rows.Where(r => r.Verdict != "GAP")
            .Where(r => Probes.TryGetValue(r.Feature, out var probe) && !probe())
            .Select(r => $"line {r.Line}: {r.Feature} is documented {r.Verdict} and the probe cannot find it")
            .ToArray();

        broken.Should().BeEmpty($"{Environment.NewLine}  "
            + string.Join(Environment.NewLine + "  ", broken) + Environment.NewLine);
    }

    /// <summary>
    /// The baseline that may only SHRINK. A gap closing is good news and still fails here, on
    /// purpose: the document would otherwise keep claiming an absence that ended, and the next
    /// reader would design around something we already have.
    /// </summary>
    [Fact]
    public void WhatWeCallAGap_IsStillMissing()
    {
        var closed = Rows.Where(r => r.Verdict == "GAP")
            .Where(r => Probes.TryGetValue(r.Feature, out var probe) && probe() == false)
            .Select(r => $"line {r.Line}: {r.Feature}")
            .ToArray();

        // A GAP probe answers TRUE while the gap is open — it asserts the absence.
        closed.Should().BeEmpty("a gap has closed; update FLUTTER-PARITY.md and move the row off GAP:"
            + $"{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", closed)}{Environment.NewLine}");
    }
}
