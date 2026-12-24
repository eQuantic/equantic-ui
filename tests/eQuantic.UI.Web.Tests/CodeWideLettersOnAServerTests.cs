using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A server measures no text, so a column of code is 0 wide on it. Each character of two cells stood in a box of two such
/// columns that cuts what is outside it, and the page showed none of them until it hydrated and measured (#2932).
/// </summary>
public class CodeWideLettersOnAServerTests
{
    [Theory]
    [InlineData("// \u6F22\u5B57\u3001\u304B\u306A 1")]
    [InlineData("// \uD55C\uAE00 \U0001F600 1")]
    public void TheirText_IsInThePage_InNoBoxOfItsOwn(string code)
    {
        var html = HtmlRenderer.RenderNode(WebRealizer.Lower(new CodeBlock(code, "csharp") { ShowLineNumbers = false },
            PhotonTheme.Instance).Render());

        System.Net.WebUtility.HtmlDecode(html).Should().Contain($">{code}<");
    }
}
