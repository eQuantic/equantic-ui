using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An entry a calculator refuses is said in the formula bar in the page's words (#989): the bar is invalid and described
/// by them, they are drawn under it and announced once, and what is typed after takes them away.
/// </summary>
public class SpreadsheetEntryRefusalTests
{
    private static (PhotonHost Host, SheetController Sheet) Open()
    {
        var calculator = new SummingCalculator { Reading = new FormulaEntry(FormulaDialect.Excel).Store };
        var sheet = new SheetController(rows: 40, cols: 6, calculator);
        var bars = new Row(gap: 4);
        bars.Add(new Flexible(new FormulaBar(sheet), 1));
        var page = new Column(gap: 4);
        page.Add(bars);
        page.Add(new Flexible(new Spreadsheet(sheet) { Width = SizeValue.Fill, Height = SizeValue.Fill }, 1));
        var host = new PhotonHost(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }, page),
            PhotonTheme.Instance, TestSettings.Light, 700, 400)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        return (host, sheet);
    }

    private static RealizeResult Frame(PhotonHost host, float time) => host.RenderFrame(new DisplayListBuilder(), time);

    private static IEnumerable<Framework.LayoutNode> Descendants(Framework.LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Descendants(child)) yield return below;
    }

    private static List<string> TextsDrawn(RealizeResult frame) =>
        [.. new[] { frame.Root }.Concat(frame.OverlayRoots).SelectMany(Descendants)
            .Select(node => node.Source).OfType<Text>().Select(text => text.Content)];

    private static SemanticNode Bar(PhotonHost host) =>
        host.Semantics().Single(node => node.Label == SdkStrings.FormulaBar);

    private static (PhotonHost Host, SheetController Sheet) Refused(string typed)
    {
        var (host, sheet) = Open();
        sheet.BeginEdit(typed, SheetEditMode.Enter);
        Frame(host, 32);
        host.TakeAnnouncements();
        sheet.CommitEdit();
        sheet.Refresh();
        Frame(host, 2000);
        return (host, sheet);
    }

    [Fact]
    public void ARefusedFormula_IsSaidUnderTheBar_InTheWordsOfThePage_AndAnnouncedOnce()
    {
        var (host, sheet) = Refused("=1+(2");
        var said = host.TakeAnnouncements();

        sheet.Editing.Should().BeTrue();
        Bar(host).Should().Match<SemanticNode>(node => node.Invalid && node.Description == SdkStrings.FormulaProblemParentheses);
        TextsDrawn(host.LastFrame!).Should().Contain(SdkStrings.FormulaProblemParentheses);
        said.Where(each => each.Text == SdkStrings.FormulaProblemParentheses).Should().ContainSingle();
        Frame(host, 4000);
        host.TakeAnnouncements().Should().NotContain(each => each.Text == SdkStrings.FormulaProblemParentheses, "and only once");
    }

    [Theory]
    [InlineData("=1+", "Misplaced")]
    [InlineData("=\"open", "Text")]
    public void EachProblem_HasItsOwnWords(string typed, string which)
    {
        var (host, _) = Refused(typed);
        var words = which == "Misplaced" ? SdkStrings.FormulaProblemMisplaced : SdkStrings.FormulaProblemText;

        Bar(host).Description.Should().Be(words);
        words.Should().NotBe(SdkStrings.FormulaProblemParentheses);
    }

    [Fact]
    public void TypingAgain_TakesTheWordsAway()
    {
        var (host, sheet) = Refused("=1+(2");

        sheet.Entry.Insert(")");
        sheet.Refresh();
        Frame(host, 2100);

        sheet.EntryProblem.Should().Be(SheetEntryProblem.None);
        Bar(host).Should().Match<SemanticNode>(node => !node.Invalid && node.Description == null);
        TextsDrawn(host.LastFrame!).Should().NotContain(SdkStrings.FormulaProblemParentheses);
    }

    [Fact]
    public void Escape_TakesTheWordsAway()
    {
        var (host, sheet) = Refused("=1+(2");

        sheet.CancelEdit();
        sheet.Refresh();
        Frame(host, 2100);

        sheet.Editing.Should().BeFalse();
        Bar(host).Should().Match<SemanticNode>(node => !node.Invalid && node.Description == null);
    }

    [Fact]
    public void EveryProblem_HasWordsInEveryLanguageOfThePage()
    {
        var problems = new[]
        {
            SdkStrings.FormulaProblemMisplaced, SdkStrings.FormulaProblemParentheses,
            SdkStrings.FormulaProblemText, SdkStrings.FormulaProblemSize,
        };

        problems.Should().OnlyHaveUniqueItems().And.OnlyContain(words => words.Length > 10);
    }
}
