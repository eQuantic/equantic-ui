using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// An element tree whose frames the web realizer lowers to markup, kept for as long as the tree is
/// drawn: the web's host of a <see cref="BuildOwner"/> (docs/ELEMENT-TREE-PLAN.md 3.6), as Photon's
/// host is the native one. The server keeps a STRUCTURAL one for a request, so a page's prefetch rounds
/// are frames of one tree and the instance that loaded is the instance drawn. A component test keeps a
/// LIVE one, which runs the lifecycle hooks a browser runs.
/// <para>
/// A frame is <see cref="Build"/>, <see cref="Lower"/> and <see cref="EndFrame"/>. A component is
/// lowered from what its position built, by the instance the position keeps; a layer (an overlay's
/// child, an anchored panel) is shown to the owner before it lowers, so what it holds builds in the
/// slot that keeps it, and a layer not lowered leaves the tree when the frame ends. Every arm of an
/// adaptive node is a position, as the web draws them all behind their gates.
/// </para>
/// <para>
/// Its components build through <see cref="ComponentBoundary"/> with a measurer that has no font, as
/// every web lowering does, and the host remembers which of them asked it: hydration's unmeasured mark
/// is per component, and in a frame the owner built every component before any lowered.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> The binding keeps the <c>BuildOwner</c> and the root element,
/// and a frame is <c>buildScope</c> then the pipeline's layout and paint, then
/// <c>finalizeTree</c>, which unmounts what left: the same three steps.
/// </para>
/// </summary>
public sealed class MarkupHost
{
    private readonly FontlessMeasurer _measurer;
    private readonly ComponentContext _context;

    /// <summary>A live host: its owner calls the lifecycle hooks, and a <c>SetState</c> marks a
    /// position for the next frame.</summary>
    /// <param name="theme">The theme every component of the tree builds and lowers with.</param>
    /// <param name="typeScale">The text scale the tree builds and lowers at.</param>
    /// <param name="density">The density the tree builds and lowers at.</param>
    /// <param name="route">The route the tree is drawn for, which its components read from their context.</param>
    /// <param name="boundary">The tree's error boundary, which a host arms with its report; a silent one
    /// when null.</param>
    /// <param name="reducedMotion">Whether the person asked for less motion, which the tree's components read
    /// from their context (#499).</param>
    /// <param name="appMode">The mode the app draws in, which the tree's components read from their context (#2613).</param>
    public MarkupHost(IAppTheme theme, TypeScale? typeScale = null, Density density = Density.Comfortable, RouteValues? route = null,
        ComponentBoundary? boundary = null, bool reducedMotion = false, ThemeMode appMode = ThemeMode.Light)
        : this(theme, typeScale, density, route, boundary, reducedMotion, appMode, live: true)
    {
    }

    private MarkupHost(IAppTheme theme, TypeScale? typeScale, Density density, RouteValues? route, ComponentBoundary? boundary,
        bool reducedMotion, ThemeMode appMode, bool live)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Theme = theme;
        Boundary = boundary ?? new ComponentBoundary();
        _measurer = new FontlessMeasurer(Boundary);
        _context = new ComponentContext(theme, typeScale, density, _measurer.Measure, route, reducedMotion: reducedMotion,
            appMode: appMode);
        // The web draws every arm of an adaptive node behind its own media rule, so each is a position.
        Owner = live
            ? new BuildOwner(BuildAt, holdsEveryArm: true)
            : BuildOwner.Structural(BuildAt, holdsEveryArm: true);
    }

    /// <summary>A structural host: a tree built for a request and never drawn again, whose owner calls
    /// no lifecycle hook. What the server keeps for a page.</summary>
    /// <param name="theme">The theme every component of the tree builds and lowers with.</param>
    /// <param name="typeScale">The text scale the tree builds and lowers at.</param>
    /// <param name="density">The density the tree builds and lowers at.</param>
    /// <param name="route">The route the tree is drawn for.</param>
    /// <param name="boundary">The tree's error boundary, which a host arms with its report; a silent one
    /// when null.</param>
    /// <param name="appMode">The mode the page is painted in, or light where it follows the system.</param>
    /// <remarks>It builds with motion as written: the server cannot know the browser's answer for less motion
    /// before the browser asks for the page, and the page settles to it once it hydrates (#499).</remarks>
    public static MarkupHost Structural(IAppTheme theme, TypeScale? typeScale = null, Density density = Density.Comfortable,
        RouteValues? route = null, ComponentBoundary? boundary = null, ThemeMode appMode = ThemeMode.Light) =>
        new(theme, typeScale, density, route, boundary, reducedMotion: false, appMode, live: false);

    /// <summary>The tree's error boundary (#1452): what its components build through, and where a failure
    /// of one is reported, described and counted.</summary>
    public ComponentBoundary Boundary { get; }

    /// <summary>
    /// The host of a write-once PAGE drawn for a request: structural, with the page component at its
    /// root. The browser builds a page's own component by itself and only what it builds through an
    /// owner, so a position's server data key is measured below the page (<see cref="ElementFrame.KeyOf"/>).
    /// </summary>
    /// <param name="theme">The theme every component of the tree builds and lowers with.</param>
    /// <param name="typeScale">The text scale the tree builds and lowers at.</param>
    /// <param name="density">The density the tree builds and lowers at.</param>
    /// <param name="route">The route the page is drawn for: the request's.</param>
    /// <param name="boundary">The request's error boundary, which the server arms with its report.</param>
    /// <param name="appMode">The mode the page is painted in, or light where it follows the system.</param>
    /// <remarks>It builds with motion as written, as <see cref="Structural"/> does (#499).</remarks>
    public static MarkupHost ForPage(IAppTheme theme, TypeScale? typeScale = null, Density density = Density.Comfortable,
        RouteValues? route = null, ComponentBoundary? boundary = null, ThemeMode appMode = ThemeMode.Light) =>
        new(theme, typeScale, density, route, boundary, reducedMotion: false, appMode, live: false) { KeyDepth = 1 };

    /// <summary>
    /// A tree drawn ONCE inside a render (#1404): an escape-hatch page's bridge, through a structural
    /// host of its own, so its components have positions and each is named by where it stands, as the
    /// browser names it (#1477), and what an earlier round loaded is put back on the fresh instance at
    /// that position before it builds. Its atomic rules, density, route, expansion scope, gradients, faces,
    /// link policy and error boundary are the render's: an escape-hatch page's bridge reads its page's route (#1395).
    /// A bridge drawn in a theme of its own hands the theme whose faces are in effect where it stands as
    /// <c>standsIn</c> (<see cref="StandsIn"/>); null draws the tree in the faces around it.
    /// </summary>
    internal static HtmlElement DrawOnce(VisualNode node, IAppTheme theme, TypeScale? typeScale, RenderChannels channels,
        IAppTheme? standsIn = null)
    {
        var host = new MarkupHost(theme, typeScale, channels.Density, channels.Route, channels.Boundary, channels.ReducedMotion,
            channels.AppMode, live: false)
        {
            Tree = channels.NextTree(),
            PutBackFrom = channels.Expansion,
            StandsIn = standsIn,
        };
        host.Build(node);
        var lowered = host.Lower(channels);
        host.EndFrame();
        return lowered;
    }

    /// <summary>
    /// The theme whose faces are in effect where this host's tree stands, when the tree is drawn in a theme of its
    /// own (a bridge's, #2300): where the host's theme's faces differ from it, the tree's root carries their face
    /// scope, as a <see cref="Primitives.Theme"/>'s child does, so the tree is drawn, and measured, in its own theme's faces,
    /// as Photon draws a frame in its theme. Null for a tree drawn in the faces around it (TS twin: the bridge's
    /// <c>scopeWhereFacesDiffer</c>).
    /// </summary>
    internal IAppTheme? StandsIn { get; init; }

    /// <summary>Which tree of its render this host draws, in the order the render draws them: what its
    /// components' server data keys start with.</summary>
    internal int Tree { get; init; }

    /// <summary>The depth its components' server data keys are measured from (<see cref="ForPage"/>).</summary>
    internal int KeyDepth { get; private init; }

    /// <summary>What earlier rounds loaded, put back onto each fresh instance before it builds: set for
    /// a tree drawn anew every round, an escape-hatch page's bridge.</summary>
    internal ComponentExpansionScope? PutBackFrom { get; init; }

    /// <summary>What the page of a live host loads, put on the fresh instances the frames after its rounds make
    /// (<see cref="LoadedData"/>). Null for a tree that loaded nothing, and on the server.</summary>
    internal LoadedData? Loaded { get; set; }

    /// <summary>
    /// Which components of the tree wait to be built while a page's data loads (<see cref="ServerDataRounds"/>), null when
    /// none does. One that waits stands at its position and builds nothing, so the frame names it and nothing of it is made
    /// without its data (#3117).
    /// </summary>
    internal Func<UiComponent, bool>? Waits { get; set; }

    /// <summary>The positions whose component waited when the owner last came to build them.</summary>
    private readonly HashSet<ComponentElement> _waiting = new(ReferenceEqualityComparer.Instance);

    /// <summary>Marks each position whose component no longer waits, so the next frame builds those, with the instance they
    /// hold, and nothing else.</summary>
    internal void BuildWhatNoLongerWaits()
    {
        foreach (var position in _waiting.Where(position => Waits?.Invoke(position.Component) != true).ToList())
        {
            _waiting.Remove(position);
            position.MarkNeedsBuild();
        }
    }

    /// <summary>A component's build, through the measurer, after what was loaded for its position is back
    /// on it; nothing for one that waits for its data.</summary>
    private VisualNode BuildAt(UiComponent component, ComponentContext context, int depth)
    {
        if (Owner.Building is { } position)
        {
            var loaded = PutBackFrom?.PutBack(component, ElementFrame.KeyAt(position, Tree, KeyDepth)) == true;
            Loaded?.Building(component, position);
            if (Waits is { } waits ? waits(component) : PutBackFrom is { LoadsFirst: true } && component is IServerPrefetch && !loaded)
            {
                _waiting.Add(position);
                // What a component that built nothing leaves at its position: no child, and nothing to lower.
                return null!;
            }

            _waiting.Remove(position);
        }

        return _measurer.Build(component, context, depth);
    }

    /// <summary>The theme the tree builds and lowers with.</summary>
    public IAppTheme Theme { get; }

    /// <summary>The owner of the tree: what a host marks a position through
    /// (<see cref="ComponentElement.MarkNeedsBuild"/>) and walks it from (<see cref="BuildOwner.Root"/>).</summary>
    public BuildOwner Owner { get; }

    /// <summary>
    /// The build phase of a frame: the first builds <paramref name="root"/>, a later one builds what
    /// was marked since, or every component with <paramref name="rebuildAll"/>.
    /// </summary>
    /// <param name="root">The tree's root node.</param>
    /// <param name="rebuildAll">Whether every component builds, not only the marked ones.</param>
    /// <returns>The root's position.</returns>
    /// <remarks>No window width is asked for: the owner holds every arm of an adaptive node, as the web
    /// draws them all behind their gates, so no arm is resolved. The width handed on is never read.</remarks>
    public Element Build(VisualNode root, bool rebuildAll = false) =>
        Owner.Build(root, _context, float.PositiveInfinity, rebuildAll);

    /// <summary>
    /// Lowers the frame <see cref="Build"/> just built. With a render's <paramref name="channels"/>, every
    /// element's style becomes atomic classes collected into its style sink, as <see cref="WebRealizer.Lower(VisualNode, IAppTheme, TypeScale?, StyleSink?, Density, ComponentBoundary?)"/>
    /// does, and the expansion scope, the gradients, the faces and the link policy are the render's (#1404).
    /// </summary>
    /// <exception cref="InvalidOperationException">Nothing was built yet.</exception>
    public HtmlElement Lower(RenderChannels? channels = null)
    {
        var root = Owner.Root ?? throw new InvalidOperationException("Nothing was built yet: call Build before Lower.");
        var visitor = new WebLoweringVisitor(_context, _measurer, new ElementFrame(root, Tree, KeyDepth), channels);
        var lowered = visitor.Lower(root.Configuration, horizontalAxis: null) ?? new RealizedElement("span");
        if (StandsIn is { } around) visitor.ScopeRoot(lowered, around);
        visitor.ScopeTypeScale(lowered);
        if (channels is not null)
            StyleAtomizer.AtomizeTree(lowered, ThemeVarMap.For(Theme), channels.Styles);
        return lowered;
    }

    /// <summary>Ends the frame: the layers it did not lower leave the tree, and a live owner runs every
    /// <c>OnUnmount</c> before any <c>OnMount</c>.</summary>
    public void EndFrame() => Owner.EndFrame();
}
