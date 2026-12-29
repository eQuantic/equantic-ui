using System.Text;
using System.Text.Json;
using DefaultUIDashboard.Screens;
using eQuantic.UI.Code;
using eQuantic.UI.Code.CSharp;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>
/// What a page's editor sends and is sent over a file of 1,600 lines, with a real C# project answering (#2937). A key costs its line,
/// whatever the file is, and a list costs what the page shows of it.
/// </summary>
public class CodeServerBudgetTests(ITestOutputHelper output)
{
    private const int Lines = 1600;

    /// <summary>A question about a text the server holds: the names, the revision, the line that changed and the caret.</summary>
    private const int AKey = 600;

    /// <summary>The longest list there is, asked for with no word typed: as many entries as a page is sent, before compression.</summary>
    private const int AList = 20_000;

    private static string Body(string last)
    {
        var text = new StringBuilder("using Drawing;\n\nvar circle = new Circle(12);\n");
        for (var line = 3; line < Lines - 1; line++) text.Append($"var total{line} = circle.Area() * {line};\n");
        return text.Append(last).ToString();
    }

    private static async Task<CodeCompletionList> AskAsync(ServedCode code, string text, CodeCompletionTrigger trigger, char? typed = null)
    {
        var document = CodeDocument.FromText(text);
        return await code.CompleteAsync(document, document.PositionOf(text.Length),
            new CodeCompletionContext(trigger, CodeLanguages.CSharp) { Character = typed }, CancellationToken.None);
    }

    [Fact]
    public async Task AKeyCostsItsLine_AndAListWhatIsShownOfIt()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", CSharpScreen.Shapes);
        // The compiler loads with the first question, and a busy machine takes its time over it: what is held here is bytes.
        await using var app = await CodeServerApp.ServingAsync(_ => project.Fork().File("Program.cs"), null, ("QuestionTimeout", "00:10:00"));
        var (code, line) = await app.OpenAsync();

        var whole = Body("");
        var words = await AskAsync(code, whole, CodeCompletionTrigger.Invoked);
        var (first, list) = (line.Sent[^1].Bytes, line.LastAnswer);
        var members = await AskAsync(code, Body("circle."), CodeCompletionTrigger.Character, '.');
        var (key, short_) = (line.Sent[^1].Bytes, line.LastAnswer);
        output.WriteLine($"{Lines} lines, {Encoding.UTF8.GetByteCount(whole)} bytes: the first question {first}, a key {key}, "
            + $"a list of {words.Items.Count} {list}, a list of {members.Items.Count} {short_}");

        members.Items.Select(item => item.Label).Should().Contain(["Area", "Radius", "Scale"]);
        line.Sent[^1].Question.Text!.Change!.Lines.Should().Equal("circle.");
        first.Should().BeGreaterThan(Encoding.UTF8.GetByteCount(whole), "the server has nothing yet, and is sent the text");
        key.Should().BeLessThan(AKey, "a key is sent as the line it changed");
        words.Items.Should().HaveCount(new CodeServerOptions().MaxItems);
        words.IsIncomplete.Should().BeTrue("the rest is asked for as the word grows");
        list.Should().BeLessThan(AList);
        short_.Should().BeLessThan(list);
    }
}
