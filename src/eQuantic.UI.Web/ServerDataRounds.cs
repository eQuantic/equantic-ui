using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The rounds that load a page's server data through a <see cref="MarkupHost"/>. A component that loads data
/// (<see cref="IServerPrefetch"/>) is asked once a frame has reached it, and it is not built until it has loaded: the
/// frame names it at its position (<see cref="ComponentExpansionScope"/>) and draws nothing there. So each is built once,
/// from its data (#3117), and one the tree leaves out is neither asked nor built.
/// <para>
/// Once a component has loaded, its positions build in the next frame, those alone, with the instance that loaded
/// (docs/ELEMENT-TREE-PLAN.md 3.7). Nothing is written back onto a fresh instance: the one that loaded is the one drawn.
/// </para>
/// <para>
/// The server and the component tester run the same rounds. What each does when
/// a page never settles is its own: the server draws what it has and says so in its log, a test fails.
/// </para>
/// <para>
/// A live host goes on drawing the page after them, and its later frames make fresh instances again, so a page that
/// settles leaves it what each component loaded (<see cref="LoadedData"/>).
/// </para>
/// </summary>
public sealed class ServerDataRounds
{
    private readonly MarkupHost _host;
    private readonly HashSet<UiComponent> _asked = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<IServerPrefetch> _pending = [];

    /// <summary>The rounds of the page <paramref name="host"/> draws.</summary>
    public ServerDataRounds(MarkupHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        _host = host;
    }

    /// <summary>The components that load data and were not asked, because the rounds stopped at their bound before
    /// them. Empty when the page has settled.</summary>
    public IReadOnlyList<IServerPrefetch> Pending => _pending;

    /// <summary>
    /// Runs the rounds until the page settles: draws a frame with <paramref name="frame"/>, which answers
    /// the scope it lowered with, asks each component that frame reached and nothing asked before through
    /// <paramref name="load"/>, ONE AT A TIME (they share the request's services, and two components
    /// resolving one scoped dependency would use it at once) and in the order the frame named them, and has their
    /// positions build in the next one. The last frame drawn is the page.
    /// <para>
    /// A component below another that loads is reached once the one above it was built, so it is asked in a later round:
    /// what is above decides, with its data, whether what is below is there. A round is a level of that nesting, and
    /// <paramref name="maxRounds"/> bounds it, for a page that composes a loader each time one has loaded would hold its
    /// request for ever. The rounds stop BEFORE loading on the last one, so nothing loads that no frame draws, and what
    /// waited is then built with its defaults, in one more frame: its markup and its state agree.
    /// </para>
    /// </summary>
    /// <param name="frame">Builds and lowers the next frame with an expansion scope armed, and answers it.</param>
    /// <param name="load">Asks one component for its data.</param>
    /// <param name="maxRounds">How many rounds may reach something to ask, the last one not asked.</param>
    /// <returns>True when the page settled; false when the rounds stopped at their bound, with
    /// <see cref="Pending"/> naming what still asked.</returns>
    public async Task<bool> RunAsync(Func<ComponentExpansionScope> frame, Func<IServerPrefetch, Task> load, int maxRounds)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(load);
        var owner = _host.Owner;
        var loaded = new Dictionary<UiComponent, List<ComponentElement>>(ReferenceEqualityComparer.Instance);
        var data = owner.Live ? new LoadedData() : null;
        _host.Loaded = data;
        _host.Waits = component => component is IServerPrefetch && !_asked.Contains(component);
        var settled = false;
        try
        {
            for (var round = 1; ; round++)
            {
                _pending = Reached(frame());
                if (_pending.Count == 0)
                {
                    if (data is not null && loaded.Count > 0 && owner.Root is { } root)
                    {
                        Collect(root, loaded);
                        data.Settle(root, loaded);
                        settled = true;
                    }

                    return true;
                }

                if (round >= maxRounds) break;

                foreach (var component in _pending)
                {
                    await load(component).ConfigureAwait(false);
                    _asked.Add((UiComponent)component);
                    loaded[(UiComponent)component] = [];
                }

                _host.BuildWhatNoLongerWaits();
            }

            _host.Waits = null;
            _host.BuildWhatNoLongerWaits();
            frame();
            return false;
        }
        finally
        {
            // A position the frames built and none of them lowered waited too, and builds in the next one a live host draws.
            _host.Waits = null;
            _host.BuildWhatNoLongerWaits();
            if (!settled) _host.Loaded = null;
        }
    }

    /// <summary>Each component <paramref name="scope"/> names that loads data and was not asked, once, in the order the
    /// frame named them.</summary>
    private List<IServerPrefetch> Reached(ComponentExpansionScope scope) =>
        scope.Expanded.Values.Where(component => component is IServerPrefetch && !_asked.Contains(component))
            .Distinct(ReferenceEqualityComparer.Instance).Cast<IServerPrefetch>().ToList();

    /// <summary>Every position holding one of the components in <paramref name="positions"/>, in tree
    /// order: one, unless a parent placed the same instance twice.</summary>
    private static void Collect(Element element, Dictionary<UiComponent, List<ComponentElement>> positions)
    {
        if (element is ComponentElement position && positions.TryGetValue(position.Component, out var held))
            held.Add(position);

        element.VisitChildren(child => Collect(child, positions));
    }
}
