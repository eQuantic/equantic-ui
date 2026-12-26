using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The specs of the classes a component's value holds, each written once (#2922). A class that holds its own kind has a
/// spec with no end, and two that hold each other, or one that many members hold, have one that doubles at every level.
/// While the walk goes on a class stands in the text as a mark. At the end each spec one place alone names is written
/// there, and the others are given names inside a function: <c>$eq.nestedSpec(($self) =&gt; ({ … replies: [$self] }))</c>.
/// </summary>
internal sealed class SpecTable
{
    private static readonly Regex Marks = new("\u0001(\\d+)\u0001", RegexOptions.Compiled);

    private readonly Dictionary<INamedTypeSymbol, Entry> _entries = new(SymbolEqualityComparer.Default);

    /// <summary>Whether the walk has come to <paramref name="type"/>, with what stands for it in another's spec: null for one
    /// described as nothing.</summary>
    public bool Knows(INamedTypeSymbol type, out string? name)
    {
        name = null;
        if (!_entries.TryGetValue(type, out var entry)) return false;
        if (!entry.IsNothing) name = entry.Named();
        return true;
    }

    /// <summary>Keeps the spec of <paramref name="type"/>, which may name it, and answers with what stands for it.</summary>
    public string? Add(INamedTypeSymbol type, Func<string?> describe)
    {
        var entry = _entries[type] = new Entry(_entries.Count);
        entry.Spec = describe();
        return entry.IsNothing ? null : entry.Named();
    }

    /// <summary><paramref name="spec"/> with each mark in it written out, or named where more than one place names it.</summary>
    public string Written(string spec)
    {
        var entries = _entries.Values.ToList();
        var shared = Marks.Matches(spec).Concat(entries.Where(entry => entry.Spec is not null).SelectMany(entry => Marks.Matches(entry.Spec!)))
            .Select(mark => entries[int.Parse(mark.Groups[1].Value)]).Where(entry => entry.Uses > 1).Distinct().ToList();
        var written = Text(spec);
        if (shared.Count == 0) return written;
        var names = string.Join(", ", shared.Select(NameIn));
        return shared.Count == 1 && written == NameIn(shared[0])
            ? $"{Eq.NestedSpec}(({names}) => ({Text(shared[0].Spec!)}))"
            : $"{Eq.NestedSpec}(({names}) => [{string.Join(", ", shared.Select(entry => Text(entry.Spec!)).Prepend(written))}])";

        string Text(string marked) => Marks.Replace(marked, mark => entries[int.Parse(mark.Groups[1].Value)] is { Uses: > 1 } entry
            ? NameIn(entry) : Text(entries[int.Parse(mark.Groups[1].Value)].Spec!));

        string NameIn(Entry entry) => shared.IndexOf(entry) is > 0 and var at ? $"$self{at + 1}" : "$self";
    }

    private sealed class Entry(int at)
    {
        private bool _isDescribed;

        /// <summary>The spec, once the walk is out of the type.</summary>
        public string? Spec
        {
            get;
            set => (field, _isDescribed) = (value, true);
        }

        /// <summary>In how many places it is named.</summary>
        public int Uses { get; private set; }

        /// <summary>Whether the class was described, and has nothing to coerce.</summary>
        public bool IsNothing => _isDescribed && Spec is null;

        public string Named()
        {
            Uses++;
            return $"\u0001{at}\u0001";
        }
    }
}
