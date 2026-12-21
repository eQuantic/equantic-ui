using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a part shows may be a node of the app's own, an icon beside its words, drawn in the look the component states
/// for that part when it names none (#1609, on #1577's content look): a select's hint in the field's role and the muted
/// colour, an upload area's title in the label role and the primary colour. Photon here, and the web in
/// <c>InputsTakeTheDevelopersContentRealizerTests</c>.
/// </summary>
public class InputsTakeTheDevelopersContentTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static Row WithAnIcon(Icons icon, string words)
    {
        var row = new Row(gap: 4) { Cross = CrossAlign.Center };
        row.Add(new Icon(icon));
        row.Add(new Text(words));
        return row;
    }

    /// <summary>The frame's layout, and the bars a frame with no text service draws for its text, one per line.</summary>
    private static (LayoutNode Root, IReadOnlyList<DrawCommand> Commands) Draw(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 800, 600);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return (host.LastFrame!.Root, builder.Build().Commands.ToArray());
    }

    /// <summary>The text node holding <paramref name="words"/>, and the colour its bars are painted in.</summary>
    private static (LayoutNode Node, Color Ink) Painted(LayoutNode root, IReadOnlyList<DrawCommand> commands, string words)
    {
        var node = Walk(root).Single(n => n.Source is Text text && text.PlainContent == words);
        var bar = commands.First(c => c.Kind == DrawCommandKind.FillRRect && node.Bounds.Contains(c.Shape.Rect.Center));
        return (node, bar.Paint.Color);
    }

    /// <summary>An icon on the line of <paramref name="words"/>, ending where they start: the app's own, which the
    /// component's chevron or picture after or above the words is not.</summary>
    private static bool BesideTheWords(LayoutNode node, LayoutNode words) =>
        node.Source is Icon && node.Bounds.Right <= words.Bounds.X + 0.5f && words.Bounds.X - node.Bounds.Right <= 8
        && node.Bounds.Bottom > words.Bounds.Y && node.Bounds.Y < words.Bounds.Bottom;

    private static Color Faded(ColorToken token) =>
        token.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);

    [Fact]
    public void ASelectsHint_ThatIsANodeWithAnIcon_IsDrawnInTheFieldsRole_AndTheMutedColour()
    {
        var (root, commands) = Draw(new Select(["Portugal", "Spain"], -1, _ => { },
            hint: WithAnIcon(Icons.Search, "Choose a country")));

        var (words, ink) = Painted(root, commands, "Choose a country");
        words.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.BodyM).LineHeight, "the field's role, which the text names not");
        words.Text.Lines.Should().HaveCount(1, "on the field's one line");
        ink.Should().Be(Faded(Theme.TextMuted), "a hint is muted, as the string hint was");
        Walk(root).Should().Contain(n => BesideTheWords(n, words), "the app's icon is drawn in the field, just before its words");
    }

    [Fact]
    public void AnUploadAreasTitle_ThatIsANodeWithAnIcon_IsDrawnInTheLabelRole_AndThePrimaryColour()
    {
        var policy = new UploadPolicy("invoices", [], 1024);
        var (root, commands) = Draw(new FileUpload(policy, _ => { }, title: WithAnIcon(Icons.Mail, "Drop the invoices")));

        var (words, ink) = Painted(root, commands, "Drop the invoices");
        words.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.Label).LineHeight, "the invitation's role");
        ink.Should().Be(Faded(Theme.TextPrimary), "the invitation's colour, as the string invitation was");
        Walk(root).Should().Contain(n => BesideTheWords(n, words), "the app's icon is drawn in the area, just before its words");
    }
}
