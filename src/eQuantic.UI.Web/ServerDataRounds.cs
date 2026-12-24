using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The rounds that load a page's server data through a <see cref="MarkupHost"/>. After each frame,
/// lowered with a <see cref="ComponentExpansionScope"/> naming its components, <see cref="Next"/> says
/// which components that load data (<see cref="IServerPrefetch"/>) are asked now; once one has loaded,
/// <see cref="Loaded"/> marks its positions, so the next frame builds those subtrees alone, with the
/// instance that loaded (docs/ELEMENT-TREE-PLAN.md 3.7). Nothing is written back onto a fresh instance:
/// the one that loaded is the one drawn.
/// <para>
/// The server and the component tester run the same rounds (<see cref="RunAsync"/>). What each does when
/// a page never settles is its own: the server draws what it has and says so in its log, a test fails.
/// </para>
/// <para>
/// A live host goes on drawing the page after them, and its later frames make fresh instances again, so a page that
/// settles leaves it what each component loaded (<see cref="LoadedData"/>).
/// </para>
/// </summary>
public sealed class ServerDataRounds
{
    /// <summary>
    /// The frames a round may take, past which the rounds stop as at their bound. A frame that reaches
    /// nothing new is not counted as a round, and asks only a component that waited its turn below
    /// another, so a page settles in a few of them a round; one that keeps reaching nothing new and never
    /// settles is building its own loaders anew, and a request must not wait on it for ever.
    /// </summary>
    private const int FramesPerRound = 4;

    private readonly MarkupHost _host;
    private readonly HashSet<UiComponent> _asked = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<ComponentElement> _seen = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<UiComponent, List<ComponentElement>> _positions = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<IServerPrefetch> _pending = [];

    /// <summary>The rounds of the page <paramref name="host"/> draws.</summary>
    public ServerDataRounds(MarkupHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        _host = host;
    }

    /// <summary>Every component of the last frame that loads data and has not been asked, the ones
    /// <see cref="Next"/> answered included. Empty when the page has settled.</summary>
    public IReadOnlyList<IServerPrefetch> Pending => _pending;

    /// <summary>
    /// Whether the last frame reached something to ask that no frame before it had: a position, or a
    /// component that holds none, which a tree drawn once makes anew each frame. What a bound on the
    /// rounds counts, so a component waiting its turn below another spends none, and a chain inside an
    /// arm drawn once cannot go on for ever.
    /// </summary>
    public bool ReachedNew { get; private set; }

    /// <summary>
    /// The components to ask now, after a frame lowered with <paramref name="scope"/> armed: each that
    /// loads data, that the frame reached and that has not been asked, in the order the scope named
    /// them. None when the page has settled.
    /// <para>
    /// A STATELESS component below another asked in the same round waits for the next one: that one's
    /// position builds again once it has loaded, and hands this position a fresh instance, since a
    /// stateless one is never kept, so what the old instance loaded would go with it. A stateful one is
    /// kept through its parent's build, and is asked now.
    /// </para>
    /// <para>
    /// A component that holds no position is asked too, with none to mark: an adaptive node's arm the
    /// element does not hold lowers as a tree drawn once, and its instance is the node the arm holds,
    /// the same from one frame to the next while its parent does not build again.
    /// </para>
    /// </summary>
    /// <param name="scope">The scope armed while the frame was lowered.</param>
    public IReadOnlyList<IServerPrefetch> Next(ComponentExpansionScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var reached = new List<UiComponent>();
        var reachedSet = new HashSet<UiComponent>(ReferenceEqualityComparer.Instance);
        foreach (var component in scope.Expanded.Values)
        {
            if (component is IServerPrefetch && !_asked.Contains(component) && reachedSet.Add(component))
                reached.Add(component);
        }

        _pending = reached.Cast<IServerPrefetch>().ToList();
        ReachedNew = false;
        _positions.Clear();
        if (reached.Count == 0) return [];

        foreach (var component in reached) _positions[component] = [];
        if (_host.Owner.Root is { } root) Collect(root, _positions);

        foreach (var held in _positions.Values)
        {
            if (held.Count == 0) ReachedNew = true;
            foreach (var position in held) ReachedNew |= _seen.Add(position);
        }

        var due = new List<IServerPrefetch>();
        foreach (var component in reached)
        {
            if (component is not StatefulComponent && _positions[component].Any(position => BelowAnotherAsking(position, reachedSet)))
                continue;
            _asked.Add(component);
            due.Add((IServerPrefetch)component);
        }

        return due;
    }

    /// <summary>
    /// Runs the rounds until the page settles: draws a frame with <paramref name="frame"/>, which answers
    /// the scope it lowered with, asks each component <see cref="Next"/> answers through
    /// <paramref name="load"/>, ONE AT A TIME (they share the request's services, and two components
    /// resolving one scoped dependency would use it at once), and marks what loaded. The last frame drawn
    /// is the page.
    /// <para>
    /// The bound counts rounds that reached something new (<see cref="ReachedNew"/>), and stops BEFORE
    /// loading on the last one, so nothing loads that no frame draws: past it the page is drawn with its
    /// defaults, its markup and its state agreeing. The frames are bounded too (four a round).
    /// </para>
    /// </summary>
    /// <param name="frame">Builds and lowers the next frame with an expansion scope armed, and answers it.</param>
    /// <param name="load">Asks one component for its data.</param>
    /// <param name="maxRounds">How many rounds may reach something new, the last one drawn and not loaded.</param>
    /// <returns>True when the page settled; false when the rounds stopped at their bound, with
    /// <see cref="Pending"/> naming what still asked.</returns>
    public async Task<bool> RunAsync(Func<ComponentExpansionScope> frame, Func<IServerPrefetch, Task> load, int maxRounds)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(load);
        // Only what loads keeps its instance from one frame to the next (BuildOwner.KeepsInstance): any
        // other stateful component takes what its parent hands it once the data is there, as it is built
        // in the browser from the same data, rather than the values its parent had before it loaded (#1776).
        var owner = _host.Owner;
        var kept = owner.KeepsInstance;
        var loaded = new List<LoadedClaim>();
        _host.Loaded = null;
        owner.KeepsInstance = static component => component is IServerPrefetch;
        try
        {
            var rounds = 0;
            for (var frames = 1; ; frames++)
            {
                var due = Next(frame());
                if (due.Count == 0)
                {
                    if (loaded.Count > 0) _host.Loaded = Keep(loaded);
                    return true;
                }

                if ((ReachedNew && ++rounds >= maxRounds) || frames >= maxRounds * FramesPerRound) return false;

                foreach (var component in due)
                {
                    var claim = owner.Live && component is UiComponent loader ? LoadedClaim.Of(loader) : null;
                    await load(component).ConfigureAwait(false);
                    if (claim is not null)
                    {
                        claim.Land();
                        loaded.Add(claim);
                    }

                    Loaded(component);
                }
            }
        }
        finally
        {
            owner.KeepsInstance = kept;
        }
    }

    /// <summary>
    /// Marks the positions of <paramref name="component"/>, which has just loaded: what it loaded
    /// changed what it builds and nothing said so, so its positions build again in the next frame, with
    /// the instance that loaded, and nothing else does. Building everything instead would hand a
    /// stateless component's position the fresh instance its parent makes, and the data would go.
    /// </summary>
    /// <param name="component">A component <see cref="Next"/> answered.</param>
    public void Loaded(IServerPrefetch component)
    {
        ArgumentNullException.ThrowIfNull(component);
        if (component is not UiComponent instance || !_positions.TryGetValue(instance, out var held)) return;
        foreach (var position in held) position.MarkNeedsBuild();
    }

    /// <summary>What was loaded, at the positions that hold it now. A component a later round took off the page
    /// leaves nothing, as nothing of it crosses.</summary>
    private LoadedData Keep(List<LoadedClaim> loaded)
    {
        var positions = new Dictionary<UiComponent, List<ComponentElement>>(ReferenceEqualityComparer.Instance);
        foreach (var claim in loaded) positions[claim.Component] = [];
        if (_host.Owner.Root is { } root) Collect(root, positions);
        var data = new LoadedData();
        foreach (var claim in loaded)
            if (positions[claim.Component] is { Count: > 0 } held) data.Keep(claim, held);
        return data;
    }

    /// <summary>Every position holding one of the components in <paramref name="positions"/>, in tree
    /// order: one, unless a parent placed the same instance twice.</summary>
    private static void Collect(Element element, Dictionary<UiComponent, List<ComponentElement>> positions)
    {
        if (element is ComponentElement position && positions.TryGetValue(position.Component, out var held))
            held.Add(position);

        element.VisitChildren(child => Collect(child, positions));
    }

    /// <summary>Whether a component above <paramref name="position"/> asks for data in this round.</summary>
    private static bool BelowAnotherAsking(Element position, HashSet<UiComponent> asking)
    {
        for (var above = position.Parent; above is not null; above = above.Parent)
        {
            if (above is ComponentElement { Component: var component } && asking.Contains(component)) return true;
        }

        return false;
    }
}
