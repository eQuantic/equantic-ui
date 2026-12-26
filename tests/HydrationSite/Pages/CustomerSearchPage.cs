using eQuantic.UI.Primitives;
using HydrationSite.Sections;

namespace HydrationSite.Pages;

/// <summary>
/// A search that asks the server at each key and stops the question before it (#3013). The action takes a
/// <see cref="CancellationToken"/>, as asynchronous .NET code does: the page hands it one of its own, and cancelling
/// that one ends the request, which cancels the token the server handed the action.
/// </summary>
[Page("/customer-search")]
public sealed class CustomerSearchPage : StatefulComponent
{
    private CancellationTokenSource? _asking;
    private string _word = "";
    private CustomersFound? _found;

    /// <summary>The page says how many it shows at most only where it wants another number.</summary>
    [ServerAction]
    public Task<CustomersFound> Find(string word, int most = 3, CancellationToken cancellationToken = default) =>
        SampleCustomers.FindAsync(word, most, cancellationToken);

    private async Task Ask(string word)
    {
        _asking?.Cancel();
        var asking = new CancellationTokenSource();
        SetState(() =>
        {
            _asking = asking;
            _word = word;
            _found = null;
        });
        if (word.Length == 0) return;

        try
        {
            var found = await Find(word, cancellationToken: asking.Token);
            SetState(() => _found = found);
        }
        catch (OperationCanceledException)
        {
            // Another word is being asked about, and its answer is the one to draw.
        }
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text("Find a customer", TypeRole.Heading, theme.TextPrimary),
            Text("Each key asks the server, and stops the question before it.", TypeRole.BodyM, theme.TextSecondary),
            TextInput(_word, word => _ = Ask(word), "Name"),
            Text(_word.Length == 0 ? "Type a name."
                : _found is null ? "Searching…"
                : _found.Names.Length == 0 ? "No customer has that name."
                : string.Join(", ", _found.Names), TypeRole.BodyL, theme.TextPrimary),
            Text(_found is null ? "" : $"Searches the server stopped: {_found.Stopped}", TypeRole.BodyM, theme.TextSecondary),
        ]));
    }
}
