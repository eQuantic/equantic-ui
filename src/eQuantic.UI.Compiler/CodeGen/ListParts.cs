using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What a list pattern reads of the value at an access: how many it holds, the elements it asks and the stretch its
/// <c>..</c> leaves, each through the member the bound pattern names, as an access of it reads it. An array, a
/// <c>List&lt;T&gt;</c> and a string are what JavaScript subscripts. A class of the app's that counts and has an indexer is
/// asked by the two, and a list's face (<c>IList&lt;T&gt;</c>) by the runtime, whichever of them it holds: read as an array,
/// neither ever matched (#3062).
/// <para>
/// .NET reads each once for the operation, so where the app may tell, or something writes between two reads, a part is read
/// by its name in the operation (<see cref="MatchParts"/>).
/// </para>
/// </summary>
internal sealed class ListParts
{
    private readonly string _access;
    private readonly ConversionContext _context;
    private readonly ListPatternSyntax _list;
    private readonly IPropertySymbol? _length;
    private readonly IPropertySymbol? _indexer;
    private readonly int _slice;

    public ListParts(ListPatternSyntax list, string access, ConversionContext context)
    {
        (_list, _access, _context) = (list, access, context);
        var bound = context.SemanticHelper.GetOperation(list) as IListPatternOperation;
        (_length, _indexer) = (bound?.LengthSymbol as IPropertySymbol, bound?.IndexerSymbol as IPropertySymbol);
        _slice = list.Patterns.IndexOf(pattern => pattern is SlicePatternSyntax);
        Count = _length is null ? $"{access}.length" : PatternConverter.Read(access, bound!.NarrowedType, _length, context);
    }

    /// <summary>How many the value holds, as JavaScript.</summary>
    public string Count { get; }

    /// <summary>Whether the pattern takes a list of one length alone.</summary>
    public bool IsWhole => _slice < 0;

    /// <summary>The elements the pattern asks for beside its <c>..</c>.</summary>
    public int Asked => IsWhole ? _list.Patterns.Count : _list.Patterns.Count - 1;

    private int Before => IsWhole ? _list.Patterns.Count : _slice;

    private int After => IsWhole ? 0 : _list.Patterns.Count - _slice - 1;

    /// <summary>The pattern written in place <paramref name="index"/> with what it is asked of, as JavaScript: an element, or for a
    /// <c>..</c> the pattern after it, of the stretch it leaves. Null for a <c>..</c> alone, which asks nothing.</summary>
    public (PatternSyntax Pattern, string Read)? At(int index) => _list.Patterns[index] switch
    {
        SlicePatternSyntax { Pattern: { } asked } slice => (asked, Stretch(slice)),
        SlicePatternSyntax => null,
        var element => (element, index < Before ? Element(index, fromEnd: false) : Element(_list.Patterns.Count - index, fromEnd: true)),
    };

    private string Element(int index, bool fromEnd)
    {
        // An indexer that takes the Index itself is handed one counted from the end, which has no form here.
        if (fromEnd && _indexer is { Parameters: [{ Type: var key }] } && key.IsNamed("System.Index")) return _context.Unhandled(_list, "index-from-end");
        return PatternConverter.IsReadOnce(_indexer, _context)
            ? _context.MatchParts.Element(_access, index, fromEnd, Count, position => Indexer.ReadAt(_indexer, _access, position, _context))
            : Indexer.ReadAt(_indexer, _access, fromEnd ? $"{Count} - {index}" : $"{index}", _context);
    }

    /// <summary>The stretch between the elements asked at both ends. An array's, a list's and a string's is JavaScript's own
    /// <c>slice</c>, which takes where it ends, and a class's its <c>Slice</c>, which takes how many.</summary>
    private string Stretch(SlicePatternSyntax slice)
    {
        var taken = (_context.SemanticHelper.GetOperation(slice) as ISlicePatternOperation)?.SliceSymbol;
        if (taken is IPropertySymbol) return _context.Unhandled(slice, "slice pattern's (its indexer takes a System.Range)");
        var read = taken is IMethodSymbol method && ObjectCreationStrategy.TwinIsWritten(method.ContainingType)
            ? $"{_access}.{method.Name.ToCamelCase()}({Before}, {Count} - {Before + After})"
            : After == 0 ? $"{_access}.slice({Before})" : $"{_access}.slice({Before}, {Count} - {After})";
        return _context.MatchParts.Slice(_access, Before, After, read);
    }
}
