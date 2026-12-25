using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Code.CSharp;

/// <summary>The places of one answer, as the editor of <paramref name="asked"/> goes to them.</summary>
internal sealed class FilePlaces(Document asked)
{
    private readonly Dictionary<DocumentId, TextLines> _lines = [];

    /// <summary>Each of <paramref name="locations"/> an app can open, once: not one in an assembly, nor in what the project writes
    /// itself, which has no path.</summary>
    public async Task<IReadOnlyList<CodeLocation>> OfAsync(IEnumerable<Location> locations, CancellationToken cancellation)
    {
        var places = new List<CodeLocation>();
        foreach (var location in locations.Where(location => location.IsInSource).Distinct())
        {
            if (asked.Project.Solution.GetDocument(location.SourceTree) is not { FilePath: { } path } holder) continue;
            if (!_lines.TryGetValue(holder.Id, out var lines))
                _lines[holder.Id] = lines = new TextLines(await holder.GetTextAsync(cancellation).ConfigureAwait(false));
            places.Add(new CodeLocation(lines.RangeOf(location.SourceSpan)) { Document = holder.Id == asked.Id ? null : path });
        }
        return places;
    }
}
