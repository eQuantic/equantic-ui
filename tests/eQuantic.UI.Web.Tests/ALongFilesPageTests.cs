using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The page a server writes for a long file. A server lays nothing out, so an editor that scrolls its code never learned how
/// tall its view was, and wrote every line of the file into the HTML (#2808).
/// </summary>
public class ALongFilesPageTests
{
    private static string File(int lines) => string.Join("\n", Enumerable.Range(0, lines).Select(i => $"    var x{i} = compute(a, {i});"));

    private static VisualNode Page(string kind, int lines) => kind switch
    {
        "capped" => new CodeEditor(File(lines), "csharp") { MaxHeight = 400 },
        "diff" => new CodeDiff(File(lines), "// changed\n" + File(lines), "csharp") { Height = SizeValue.Fill, Context = lines },
        "hug" => new CodeEditor(File(lines), "csharp"),
        _ => new CodeEditor(File(lines), "csharp") { Height = SizeValue.Fill },
    };

    /// <summary>The lines drawn: the runs of text that hold the word each line has once. The field a person types into holds
    /// the few lines around the caret besides, for a screen reader, and it draws none.</summary>
    private static int Lines(HtmlNode node) => node.Tag == "textarea" ? 0 :
        (node.TextContent?.Contains("compute", StringComparison.Ordinal) == true ? 1 : 0) + node.Children.Sum(Lines);

    private static int Written(string kind, int lines) =>
        Lines(WebRealizer.Lower(Page(kind, lines), PhotonTheme.Instance, TypeScale.None, new StyleSink()).Render());

    [Theory]
    [InlineData("fill", 280)]
    [InlineData("capped", 45)]
    [InlineData("diff", 560)]
    public void ALongFilesPage_HoldsTheLinesAViewCanShow(string kind, int most)
    {
        var (few, many) = (Written(kind, 1_000), Written(kind, 5_000));

        many.Should().Be(few, "what a page holds of a file does not grow with it");
        many.Should().BeInRange(20, most);
    }

    [Fact]
    public void AnEditorAsTallAsItsCode_IsWrittenWhole() => Written("hug", 1_000).Should().Be(1_000);
}
