using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Whose the server's data is, in a tree a LIVE host goes on drawing once its page has loaded
/// (<see cref="ServerDataRounds"/>): what a component test draws after a tap. It is the browser's rule
/// (<c>shared/lowering/server-data.ts</c>, #2677), so a test shows what the browser shows (#2726):
/// <list type="bullet">
/// <item>the element that holds a component's data keeps it, wherever its key moves it, and puts it on every
/// fresh instance its parent makes, while the component is handed what it was handed when it loaded: the same values, or
/// the very object, whatever has been done to it since (#2942);</item>
/// <item>a component handed what another one of the page was loaded with takes that one's data: a list with no
/// keys, a section that closed and opened again;</item>
/// <item>an element handed what nothing was loaded for keeps its data beside the parent's new argument, and one
/// that holds none has its defaults, since nothing loads again.</item>
/// </list>
/// <para>
/// A component with state keeps its instance, and what it loaded with it, so only a new one asks. The data is the tree's
/// it was loaded for: a root that takes that tree's place has none. A server builds nothing after its rounds, and its host
/// keeps none of this.
/// </para>
/// </summary>
internal sealed class LoadedData
{
    /// <summary>Every loader the rounds have built, as its parent made it.</summary>
    private readonly Dictionary<UiComponent, LoadedClaim> _met = new(ReferenceEqualityComparer.Instance);
    private readonly List<LoadedClaim> _claims = [];
    private readonly ConditionalWeakTable<Element, LoadedClaim> _held = [];
    private readonly ConditionalWeakTable<UiComponent, LoadedData> _answered = [];
    /// <summary>The root of the tree the data was loaded for, once it has settled.</summary>
    private Element? _root;

    /// <summary>
    /// Asked before <paramref name="component"/> builds at <paramref name="position"/>. While the page loads, it notes
    /// what each loader was handed; afterwards it puts on a fresh instance what was loaded for it. An instance asks once:
    /// it holds its own state from then on.
    /// </summary>
    public void Building(UiComponent component, Element position)
    {
        if (component is not IServerPrefetch) return;
        if (_root is null)
        {
            if (!_met.ContainsKey(component)) _met.Add(component, LoadedClaim.Of(component));
            return;
        }

        if (!_answered.TryAdd(component, this) || !ReferenceEquals(RootOf(position), _root)) return;
        var handed = HandedValues.Of(component);
        var held = _held.TryGetValue(position, out var own) ? own : null;
        // Of those loaded for a component handed the same, the one with the very objects, then the element's own, and then
        // the first on the page.
        var claim = held?.IsFor(handed) == true && held.OthersIn(handed) == 0 ? held
            : (held is null ? _claims : _claims.Prepend(held)).Where(loaded => loaded.IsFor(handed)).MinBy(loaded => loaded.OthersIn(handed)) ?? held;
        if (claim is null) return;
        _held.AddOrUpdate(position, claim);
        claim.PutOn(component, handed);
    }

    /// <summary>
    /// The page has loaded: each component in <paramref name="loaded"/> leaves what it holds at the positions that hold
    /// it, under <paramref name="root"/>. One a later round took off the page has none, and leaves nothing, as nothing of
    /// it crosses.
    /// </summary>
    public void Settle(Element root, IReadOnlyDictionary<UiComponent, List<ComponentElement>> loaded)
    {
        // Two of a type, handed the same and loaded with two things: a component that comes to the page later takes what the
        // first of them on the page holds, as the browser reads the document, whichever of them loaded first.
        var places = new Dictionary<Element, int>(ReferenceEqualityComparer.Instance);
        Place(root);
        foreach (var (component, positions) in loaded.Where(entry => entry.Value.Count > 0).OrderBy(entry => places[entry.Value[0]]))
        {
            if (!_met.TryGetValue(component, out var claim)) continue;
            claim.Land((UiComponent)positions[0].Configuration);
            _claims.Add(claim);
            _answered.AddOrUpdate(component, this);
            foreach (var position in positions) _held.AddOrUpdate(position, claim);
        }

        _met.Clear();
        _root = root;

        void Place(Element element)
        {
            places.TryAdd(element, places.Count);
            element.VisitChildren(Place);
        }
    }

    private static Element RootOf(Element position)
    {
        var root = position;
        while (root.Parent is { } above) root = above;
        return root;
    }
}
