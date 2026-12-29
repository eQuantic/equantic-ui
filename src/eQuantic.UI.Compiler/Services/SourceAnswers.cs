using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What was asked of the source of a compilation, each answer read once, with the files whose syntax it read: a compile that takes
/// an answer another computed notes those files as its own reads (#1281), or a save that changed one of them would leave its
/// module stale.
/// </summary>
internal sealed class SourceAnswers<TAsked, TAnswer>(IEqualityComparer<TAsked>? comparer = null) where TAsked : notnull
{
    private readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<TAsked, (TAnswer Answer, string[] Read)>> _known = new();

    /// <summary>What <paramref name="answer"/> says of <paramref name="asked"/>, read once for each compilation.</summary>
    public TAnswer Of(TAsked asked, Compilation compilation, Func<TAsked, Compilation, TAnswer> answer)
    {
        var known = _known.GetValue(compilation, _ => new ConcurrentDictionary<TAsked, (TAnswer, string[])>(comparer));
        if (!known.TryGetValue(asked, out var told))
        {
            using var reads = SourceReads.Begin();
            var said = answer(asked, compilation);
            known[asked] = told = (said, reads.Files.ToArray());
        }
        SourceReads.Note(told.Read);
        return told.Answer;
    }
}
