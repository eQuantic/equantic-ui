using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The web's half of <c>InputsTakeTheDevelopersContentTests</c> (#1609): a part's content that is a node of the app's
/// own, an icon beside its words, is written inside the box that states the part's colour, so the words take it as the
/// string did, and the icon is written before them.
/// </summary>
public class InputsTakeTheDevelopersContentRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static Row WithAnIcon(Icons icon, string words)
    {
        var row = new Row(gap: 4) { Cross = CrossAlign.Center };
        row.Add(new Icon(icon));
        row.Add(new Text(words));
        return row;
    }

    /// <summary>The colour the nearest box around the text <paramref name="words"/> states, and whether an icon is
    /// written before the words in the row that holds them.</summary>
    private static (string? Colour, bool IconBefore) Written(HtmlNode tree, string words)
    {
        var parents = new Dictionary<HtmlNode, HtmlNode>(ReferenceEqualityComparer.Instance);
        var all = new List<HtmlNode>();
        void Index(HtmlNode node)
        {
            all.Add(node);
            foreach (var child in node.Children)
            {
                parents[child] = node;
                Index(child);
            }
        }
        Index(tree);
        var text = all.Single(n => n.Tag == "#text" && n.TextContent == words);

        string? colour = null;
        for (var at = parents.GetValueOrDefault(text); at is not null && colour is null; at = parents.GetValueOrDefault(at))
            if (at.Attributes.TryGetValue("style", out var style)
                && style!.Split(';').Select(d => d.Trim()).FirstOrDefault(d => d.StartsWith("color:", StringComparison.Ordinal)) is { } found)
                colour = found["color:".Length..].Trim();

        // The row is the nearest ancestor holding more than the words: its first child holds the icon's svg.
        var row = parents[text];
        while (row.Children.Count < 2 && parents.ContainsKey(row)) row = parents[row];
        var iconBefore = row.Children.Count >= 2 && Holds(row.Children[0], "svg") && !Holds(row.Children[0], words);
        return (colour, iconBefore);
    }

    private static int Count(HtmlNode node, string tag) =>
        (node.Tag == tag ? 1 : 0) + node.Children.Sum(child => Count(child, tag));

    private static bool Holds(HtmlNode node, string tagOrWords) =>
        node.Tag == tagOrWords || node.TextContent == tagOrWords || node.Children.Any(child => Holds(child, tagOrWords));

    [Fact]
    public void ASelectsHint_ThatIsANodeWithAnIcon_IsWrittenInTheMutedColour_AfterItsIcon()
    {
        var tree = WebRealizer.Lower(new Select(["Portugal", "Spain"], -1, _ => { },
            hint: WithAnIcon(Icons.Search, "Choose a country")), Theme).Render();

        var (colour, iconBefore) = Written(tree, "Choose a country");
        colour.Should().Be(TokenCss.Value(Theme.TextMuted), "a hint is muted, as the string hint was");
        iconBefore.Should().BeTrue("the app's icon is written in the field, before its words");
        var plain = WebRealizer.Lower(new Select(["Portugal", "Spain"], -1, _ => { }, hint: "Choose a country"), Theme).Render();
        Count(tree, "svg").Should().Be(Count(plain, "svg") + 1, "the app's icon is one more than the field draws itself");
    }

    [Fact]
    public void AnUploadAreasTitle_ThatIsANodeWithAnIcon_IsWrittenInThePrimaryColour_AfterItsIcon()
    {
        var tree = WebRealizer.Lower(new FileUpload(new UploadPolicy("invoices", [], 1024), _ => { },
            title: WithAnIcon(Icons.Mail, "Drop the invoices")), Theme).Render();

        var (colour, iconBefore) = Written(tree, "Drop the invoices");
        colour.Should().Be(TokenCss.Value(Theme.TextPrimary), "the invitation's colour, as the string invitation was");
        iconBefore.Should().BeTrue("the app's icon is written in the area, before its words");
        // The area draws a picture of its own, so the app's icon is told apart by count: one more than the same area
        // titled by the plain string, which a component that dropped the node and kept its words would equal.
        var plain = WebRealizer.Lower(new FileUpload(new UploadPolicy("invoices", [], 1024), _ => { },
            title: "Drop the invoices"), Theme).Render();
        Count(tree, "svg").Should().Be(Count(plain, "svg") + 1, "the app's icon is one more than the area draws itself");
    }
}
