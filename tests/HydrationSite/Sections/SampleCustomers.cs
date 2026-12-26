using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>
/// The customers the search page asks for, held by the server. A word of one letter takes it three seconds, as a
/// search that matches half a table does, and its token stops it: what it stopped is counted, since a page that has
/// left has no other way to see that its question was dropped.
/// </summary>
[ServerOnly]
public static class SampleCustomers
{
    private static readonly string[] Names =
        ["Ana Prado", "André Nunes", "Ateliê Norte", "Julia Lemos", "Loja Verde", "Marcos Ribeiro", "Paulo Cardoso"];

    private static int _stopped;

    /// <summary>The first <paramref name="most"/> customers whose name holds <paramref name="word"/>.</summary>
    public static async Task<CustomersFound> FindAsync(string word, int most, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(word.Length > 1 ? 50 : 3000, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Interlocked.Increment(ref _stopped);
            throw;
        }

        var found = Names.Where(name => name.Contains(word, StringComparison.OrdinalIgnoreCase)).Take(most).ToArray();
        return new CustomersFound(found, _stopped);
    }
}
