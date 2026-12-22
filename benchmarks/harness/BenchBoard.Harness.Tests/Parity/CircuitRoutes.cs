using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;

namespace BenchBoard.Harness.Tests.Parity;

/// <summary>The router of the test circuit: with it, a link is a message to the server and not a page load.</summary>
public sealed class CircuitRoutes : ComponentBase
{
    private static readonly RenderFragment<RouteData> Page = data => builder =>
    {
        builder.OpenComponent<RouteView>(0);
        builder.AddComponentParameter(1, nameof(RouteView.RouteData), data);
        builder.CloseComponent();
    };

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<Router>(0);
        builder.AddComponentParameter(1, nameof(Router.AppAssembly), typeof(CircuitRoutes).Assembly);
        builder.AddComponentParameter(2, nameof(Router.Found), Page);
        builder.CloseComponent();
    }
}
