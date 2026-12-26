using System.Collections.Generic;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests.Rendering;

/// <summary>
/// A parser drops a line break that comes right after the start tag of a <c>textarea</c> or a <c>pre</c>, so text that starts
/// with one is written with one more (#2836): a field of several lines whose value began with an empty line showed it in the
/// browser's page and not in the server's, and the next edit wrote the value without it.
/// </summary>
public class HtmlRendererFirstLineBreakTests
{
    private static HtmlNode Holding(string tag, string content) =>
        new() { Tag = tag, Attributes = new Dictionary<string, string?>(), Children = [HtmlNode.Text(content)] };

    [Theory]
    [InlineData("textarea", "\nquoted", "<textarea>\n\nquoted</textarea>")]
    [InlineData("textarea", "\n\nquoted", "<textarea>\n\n\nquoted</textarea>")]
    [InlineData("textarea", "\r\nquoted", "<textarea>\n\r\nquoted</textarea>")]
    [InlineData("pre", "\ncode", "<pre>\n\ncode</pre>")]
    [InlineData("textarea", "one\ntwo", "<textarea>one\ntwo</textarea>")]
    [InlineData("textarea", "", "<textarea></textarea>")]
    [InlineData("div", "\nwords", "<div>\nwords</div>")]
    public void TextThatStartsWithALineBreak_KeepsItWhereAParserDropsOne(string tag, string content, string html) =>
        HtmlRenderer.RenderNode(Holding(tag, content)).Should().Be(html);

    [Fact]
    public void TheTextOfTheElementItself_KeepsItToo() =>
        HtmlRenderer.RenderNode(new HtmlNode { Tag = "pre", Attributes = new Dictionary<string, string?>(), TextContent = "\ncode" })
            .Should().Be("<pre>\n\ncode</pre>");
}
