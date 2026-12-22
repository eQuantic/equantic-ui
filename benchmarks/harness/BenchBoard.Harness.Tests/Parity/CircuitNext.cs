using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BenchBoard.Harness.Tests.Parity;

/// <summary>The page the form links to. It takes its time before its first render, which is the answer to a change of route.</summary>
[Route("/next")]
public sealed class CircuitNext : ComponentBase
{
    private string _confirmation = "";

    [Inject]
    public required NavigationManager Navigation { get; set; }

    protected override void OnInitialized()
    {
        var host = new Uri(Navigation.Uri).Host;
        // Off the circuit's own context, which this blocks.
        _confirmation = Task.Run(() => HeldAnswer.For(host)).GetAwaiter().GetResult();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "id", "confirmation");
        builder.AddContent(2, _confirmation);
        builder.CloseElement();
    }
}
