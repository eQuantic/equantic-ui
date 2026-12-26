namespace eQuantic.UI.Web;

/// <summary>
/// Where each hash's walk stands: the one way a registry that owns its names (<see cref="StyleSink"/>,
/// <see cref="GradientSink"/>) takes the next free name of a key's probe sequence (#1947).
/// <para>
/// Two keys that share a hash share every probe, since the hash goes on from the same 32 bits, and a registry never
/// frees a name. So a key goes on from the probe the last one with its hash stopped at, and is given the name a walk
/// from probe 0 would find: n keys that share a hash take n steps between them, where each walk from probe 0 passed
/// every name the others held. The TypeScript twin is <c>NameProbes</c>.
/// </para>
/// </summary>
internal sealed class NameProbes
{
    /// <summary>A hash's state to the first probe no key of that hash has been offered yet.</summary>
    private readonly Dictionary<uint, int> _next = [];

    /// <summary>
    /// Takes the first free name of the sequence of <paramref name="state"/>: <paramref name="propose"/> spells the name
    /// of a probe, and <paramref name="take"/> takes it for the key, or answers false when another key holds it.
    /// </summary>
    public string Take(uint state, Func<uint, int, string> propose, Func<string, bool> take)
    {
        var probe = _next.GetValueOrDefault(state);
        string name;
        do name = propose(state, probe++);
        while (!take(name));
        _next[state] = probe;
        return name;
    }
}
