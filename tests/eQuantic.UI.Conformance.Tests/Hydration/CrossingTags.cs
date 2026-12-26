using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A collection of the app's own, which crosses as the list of its items.</summary>
public sealed class CrossingTags : IEnumerable<string>
{
    private readonly List<string> _tags = new();

    public void Add(string tag) => _tags.Add(tag);

    public string Said() => _tags.Count == 0 ? "none" : string.Join("+", _tags);

    public IEnumerator<string> GetEnumerator()
    {
        foreach (var tag in _tags) yield return tag;
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
