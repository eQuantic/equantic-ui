using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>
/// What a question costs, counted in work and never in time: what the next one keeps of the one before, and what it allocates.
/// A clock would answer for the machine; how long each takes is measured apart, in the design of the change that brought it.
/// </summary>
public class CSharpWorkTests
{
    private const int Files = 40;

    private static string Source(int number) => string.Join("\n",
        ["namespace App;", $"public class Type{number}", "{", .. Enumerable.Range(0, 60).Select(at => $"    public int Member{at}(int value) => value + {at};"), "}"]);

    private static readonly string Edited = string.Join("\n",
        ["namespace App;", "public class Program", "{", .. Enumerable.Range(0, 400).Select(at => $"    int Of{at}(Type{at % Files} type) => type.Member{at % 60}({at});"),
            "    void Main(Type1 type)", "    {", "        ty", "    }", "}"]);

    private static readonly CodePosition Caret = new(405, 10);

    private static CSharpProject Project()
    {
        var project = new CSharpProject();
        for (var i = 0; i < Files; i++) project.Add($"Type{i}.cs", Source(i));
        return project;
    }

    /// <summary>The document one character on, which shares every other line with it, as the editor's own does.</summary>
    private static CodeDocument Typed(CodeDocument document, CodePosition at, string text)
    {
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Apply(new CodeRange(at), text);
        return editor.Document;
    }

    private static Task<CodeCompletionList> AskAsync(CSharpFile file, CodeDocument document, CodePosition caret) =>
        file.CompleteAsync(document, caret, new CodeCompletionContext(CodeCompletionTrigger.Typing, CodeLanguages.CSharp), default);

    /// <summary>What a question reads: the text it carries is the file's from then on, as <see cref="CSharpFile.CompleteAsync"/> says.</summary>
    private static Task<Document> ReadAsync(CSharpFile file, CodeDocument document)
    {
        file.Document = document;
        return file.ReadAsync(document, default);
    }

    [Fact]
    public async Task AnEditOfOneFile_LeavesTheOthersAndTheReferencesAsTheyWere()
    {
        var project = Project();
        var file = project.File("Program.cs");
        var before = await ReadAsync(file, CodeDocument.FromText(Edited));
        var bound = (await before.Project.GetCompilationAsync())!;

        var after = await ReadAsync(file, Typed(file.Document, Caret, "p"));
        var again = (await after.Project.GetCompilationAsync())!;

        again.Should().NotBeSameAs(bound);
        var kept = bound.SyntaxTrees.Intersect(again.SyntaxTrees, ReferenceEqualityComparer.Instance).Count();
        kept.Should().Be(Files + 1, "every file but the one edited, and the usings, are the trees they were");
        var text = bound.GetSpecialType(SpecialType.System_String).ContainingAssembly;
        again.GetSpecialType(SpecialType.System_String).ContainingAssembly.Should().BeSameAs(text, "the references are bound once");
    }

    /// <summary>The members of the file being edited are 400, and one is typed in: the others are read again as they were.</summary>
    [Fact]
    public async Task AnEditOfOneLine_KeepsTheRestOfItsFile()
    {
        var file = Project().File("Program.cs");
        var before = await (await ReadAsync(file, CodeDocument.FromText(Edited))).GetSyntaxRootAsync();

        var after = await (await ReadAsync(file, Typed(file.Document, Caret, "p"))).GetSyntaxRootAsync();

        var members = before!.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>().ToList();
        var again = after!.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>().ToList();
        members.Should().HaveCount(401);
        members.Zip(again).Count(pair => pair.First.IsIncrementallyIdenticalTo(pair.Second)).Should().BeGreaterThan(395);
    }

    [Fact]
    public async Task AQuestionAskedTwiceOfTheSameText_ReadsItOnce()
    {
        var file = Project().File("Program.cs");
        var document = CodeDocument.FromText(Edited);

        var first = await ReadAsync(file, document);

        (await ReadAsync(file, document)).Should().BeSameAs(first);
    }

    /// <summary>A word already left is asked for with the text it was typed in, and does not take the project back to it.</summary>
    [Fact]
    public async Task AQuestionOfAnOlderText_IsAnsweredFromIt_AndTheProjectStaysWhereItIs()
    {
        var file = new CSharpProject().File("Program.cs");
        var (older, newer) = (CodeDocument.FromText("class Older;"), CodeDocument.FromText("class Newer;"));
        file.Document = newer;

        var late = await file.ReadAsync(older, default);

        (await late.GetTextAsync()).ToString().Should().Be("class Older;");
        file.Document.Should().BeSameAs(newer);
        (await (await file.ReadAsync(newer, default)).GetTextAsync()).ToString().Should().Be("class Newer;");
    }

    [Fact]
    public async Task AQuestion_LeavesTheThreadThatAsks()
    {
        var file = new CSharpProject().File("Program.cs");
        var document = CodeDocument.FromText(Edited);
        await AskAsync(file, document, Caret);
        var typed = Typed(document, Caret, "p");

        // What the asking thread does of it, the first edit of a file of 400 members, is what hands it over.
        var before = GC.GetAllocatedBytesForCurrentThread();
        var asking = AskAsync(file, typed, new CodePosition(405, 11));
        var asked = GC.GetAllocatedBytesForCurrentThread() - before;

        asked.Should().BeLessThan(8 * 1024);
        (await asking).Labels().Should().Contain("type");
    }

    /// <summary>What a question allocates in all, on every thread, is of the size of its answer: not of the project's, which is
    /// parsed and bound once.</summary>
    [Fact]
    public async Task TheNextQuestion_AllocatesLittleOfWhatTheFirstDid()
    {
        var file = Project().File("Program.cs");
        var document = CodeDocument.FromText(Edited);
        var caret = Caret;

        var first = await MeasuredAsync(() => AskAsync(file, document, caret));
        var next = new List<long>();
        foreach (var letter in "pepepe")
        {
            document = Typed(document, caret, letter.ToString());
            caret = caret with { Column = caret.Column + 1 };
            next.Add(await MeasuredAsync(() => AskAsync(file, document, caret)));
        }

        next.Order().ElementAt(next.Count / 2).Should().BeInRange(64 * 1024, first / 2, "the first took {0:N0} bytes and the next {1}", first, string.Join(", ", next));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<long> MeasuredAsync(Func<Task<CodeCompletionList>> ask)
    {
        var before = GC.GetTotalAllocatedBytes(precise: true);
        await ask();
        return GC.GetTotalAllocatedBytes(precise: true) - before;
    }
}
