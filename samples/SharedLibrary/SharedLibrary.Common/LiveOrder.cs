using eQuantic.UI.Primitives;
using SharedLibrary.Domain;

namespace SharedLibrary.Common;

/// <summary>A base for what shows the last order, in a property only the library sets. It holds a record of the Domain
/// project, which crosses with its own type.</summary>
public abstract class LiveOrder : StatelessComponent, IServerPrefetch
{
    /// <summary>The last order's total, or null before it is loaded.</summary>
    protected Money? Last { get; private set; }

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        Last = new Money(12.75m, "EUR");
        return Task.CompletedTask;
    }
}
