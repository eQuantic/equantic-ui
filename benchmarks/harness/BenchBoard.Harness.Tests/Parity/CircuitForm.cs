using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace BenchBoard.Harness.Tests.Parity;

/// <summary>The test page's form on a real Blazor Server circuit: its first submit is refused, and the next one is answered by the server.</summary>
[Route("/form")]
public sealed class CircuitForm : ComponentBase
{
    private string _errors = "";
    private string _confirmation = "";

    [Inject]
    public required NavigationManager Navigation { get; set; }

    private async Task SubmitAsync()
    {
        if (_errors.Length == 0)
        {
            _errors = TestPages.Refusal;
            return;
        }

        _confirmation = await HeldAnswer.For(new Uri(Navigation.Uri).Host);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, TestPages.FirstItem);
        builder.OpenElement(1, "button");
        builder.AddAttribute(2, "id", "submit");
        builder.AddAttribute(3, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, SubmitAsync));
        builder.AddContent(4, "Submit");
        builder.CloseElement();
        Paragraph(builder, 5, "error-summary", _errors);
        Paragraph(builder, 8, "confirmation", _confirmation);
        builder.OpenElement(11, "a");
        builder.AddAttribute(12, "id", "nav-next");
        builder.AddAttribute(13, "href", "/next");
        builder.AddContent(14, "Next");
        builder.CloseElement();
    }

    private static void Paragraph(RenderTreeBuilder builder, int sequence, string id, string text)
    {
        builder.OpenElement(sequence, "p");
        builder.AddAttribute(sequence + 1, "id", id);
        builder.AddContent(sequence + 2, text);
        builder.CloseElement();
    }
}
