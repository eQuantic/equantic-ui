using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the shared stylesheet says of a word's room (#2930) finds each declaration by the class the atomizer gives it. One the
/// realizer writes in other words, <c>align-items:start</c> say, would have another class, and the rule would say nothing to
/// anyone. What the rules do in a browser is <c>tests/e2e/tests/long-word.spec.ts</c>.
/// </summary>
public partial class WordRoomTests
{
    [Fact]
    public void EveryClassTheRulesName_IsOneTheRealizerWrites()
    {
        var page = new Column(cross: CrossAlign.Start);
        foreach (var cross in new[] { CrossAlign.Start, CrossAlign.Center, CrossAlign.End, CrossAlign.Stretch })
        {
            page.Add(new Column(cross: cross) { AlignSelf = cross });
            page.Add(new Row(cross: cross));
        }
        var line = new Row(wrap: true);
        line.Add(new Flexible(new Text("a share")));
        page.Add(line);
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Text("a cell"));
        stack.Add(new Positioned(new Text("a corner"), top: 0, start: 0) { ShiftX = -0.5f });
        page.Add(stack);
        page.Add(new Pinned(new Text("a header")) { Float = true });
        page.Add(new MergeSemantics(new Text("one stop")));
        page.Add(new ScrollView(new Text("what it scrolls to"), ScrollAxis.Horizontal));

        var written = ClassesOf(WebRealizer.Lower(page, PhotonTheme.Instance, 1f, new StyleSink()).Render()).ToHashSet();

        var named = AClass().Matches(WordRoom.Rules()).Select(match => match.Value).Distinct().ToList();
        named.Should().NotBeEmpty();
        named.Except(written).Should().BeEmpty();
    }

    private static IEnumerable<string> ClassesOf(HtmlNode node) =>
        (node.Attributes.GetValueOrDefault("class") ?? "").Split(' ').Concat(node.Children.SelectMany(ClassesOf));

    [GeneratedRegex(@"(?<=\.)eq-[a-z0-9]+")]
    private static partial Regex AClass();
}
