using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Whose the server's data is, in a tree a LIVE host goes on drawing once its page has loaded
/// (<see cref="ServerDataRounds"/>): what a component test draws after a tap. It is the browser's rule
/// (<c>shared/lowering/server-data.ts</c>, #2677), so a test shows what the browser shows (#2726):
/// <list type="bullet">
/// <item>the element that holds a component's data keeps it, wherever its key moves it, and puts it on every
/// fresh instance its parent makes, while the component is handed what it was handed when it loaded;</item>
/// <item>a component handed what another one of the page was loaded with takes that one's data: a list with no
/// keys, a section that closed and opened again;</item>
/// <item>an element handed what nothing was loaded for keeps its data beside the parent's new argument, and one
/// that holds none has its defaults, since nothing loads again.</item>
/// </list>
/// <para>
/// A component with state keeps its instance, and what it loaded with it, so only a new one asks. A server builds
/// nothing after its rounds, and its host keeps none of this.
/// </para>
/// </summary>
internal sealed class LoadedData
{
    private readonly List<LoadedClaim> _claims = [];
    private readonly ConditionalWeakTable<Element, LoadedClaim> _held = [];
    private readonly ConditionalWeakTable<UiComponent, LoadedData> _answered = [];

    /// <summary>Keeps <paramref name="claim"/> at <paramref name="positions"/>, where the instance that loaded stands.</summary>
    public void Keep(LoadedClaim claim, IEnumerable<ComponentElement> positions)
    {
        _claims.Add(claim);
        _answered.AddOrUpdate(claim.Component, this);
        foreach (var position in positions) _held.AddOrUpdate(position, claim);
    }

    /// <summary>Puts on <paramref name="component"/>, which <paramref name="position"/> is about to build, what was
    /// loaded for it. An instance asks once: it holds its own state from then on.</summary>
    public void PutBack(UiComponent component, Element position)
    {
        if (component is not IServerPrefetch || !_answered.TryAdd(component, this)) return;
        var handed = HandedValues.Of(component);
        var held = _held.TryGetValue(position, out var own) ? own : null;
        var claim = held?.IsFor(handed) == true ? held : _claims.Find(loaded => loaded.IsFor(handed)) ?? held;
        if (claim is null) return;
        _held.AddOrUpdate(position, claim);
        claim.PutOn(component, handed);
    }
}
