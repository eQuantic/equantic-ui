using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What accepting writes, in the editor's own session: a list opened by typing, an entry selected, and Enter.</summary>
public sealed class CSharpAcceptedTests : IDisposable
{
    private readonly TestUiThread _ui = new();
    private readonly CSharpFile _file = new CSharpProject().File("Program.cs");

    public void Dispose() => _ui.Dispose();

    /// <summary>An editor of <paramref name="marked"/>, whose caret is its <c>|</c>, once <paramref name="typed"/> is typed and the
    /// list it opened shows <paramref name="label"/>, selected and resolved: with what <paramref name="resolved"/> asks for, its
    /// signature when nothing else is said.</summary>
    private CodeEditorController Offered(string marked, string typed, string label, Func<CodeCompletionItem, bool>? resolved = null,
        ICodeLanguage? language = null)
    {
        var (document, caret) = Asked.At(marked);
        var editor = new CodeEditorController(document.Text, language ?? CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        foreach (var character in typed) editor.HandleText(character.ToString());
        _ui.Until(() => editor.Completion.Items.Any(match => match.Item.Label == label), $"a list with {label}");
        while (editor.Completion.Items[editor.Completion.Selected].Item.Label != label) editor.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);
        _ui.Until(() => (resolved ?? (item => item.Detail is not null))(editor.Completion.Items[editor.Completion.Selected].Item), $"what {label} is");
        return editor;
    }

    [Fact]
    public void AMember_IsWrittenAfterItsDot()
    {
        var editor = Offered("class P { void M(string s) { s|; } }", ".Subs", "Substring");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be("class P { void M(string s) { s.Substring; } }");
    }

    /// <summary>The list a character opens selects its first entry, which nobody asked for unless the place expects it: a second
    /// dot is a range, and a dot after a value of an enum expected takes the enum.</summary>
    [Theory]
    [InlineData("class P { void M(int[] a, int s) { a = a[s|]; } }", ".", "class P { void M(int[] a, int s) { a = a[s..]; } }")]
    [InlineData("class P { DayOfWeek Day =|; }", " ", "class P { DayOfWeek Day = DayOfWeek.; }")]
    [InlineData("class P { FileAttributes Kept =|; }", " ", "class P { FileAttributes Kept = FileAttributes.; }")] // and `FileAttribute`, not imported, begins it
    public void ADotOverNoWord_TakesWhatIsExpected_AndNothingElse(string marked, string opening, string written)
    {
        var (document, caret) = Asked.At(marked);
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        editor.HandleText(opening);
        _ui.Until(() => editor.Completion.IsOpen, "a list");

        editor.HandleText(".");

        editor.Document.Text.Should().Be(written);
    }

    /// <summary>A word cut short is finished by the character after it, beside a type that is not imported and has the same name, and
    /// a snippet of Roslyn's that begins the word. The type expected after <c>new</c> is finished before its first letter.</summary>
    [Theory]
    [InlineData("Cons.", "Console.")]
    [InlineData("Stac<", "Stack<")]
    [InlineData("fore ", "foreach ")]
    [InlineData("Cons[", "Console[]")]
    [InlineData("P a = new (", "P a = new P()")]
    public void AWordCutShort_IsFinishedByACharacter(string typed, string written) =>
        Answered("class P { void M() { | } }", typed).Document.Text.Should().Be($"class P {{ void M() {{ {written} }} }}");

    /// <summary>An enum expected is taken by the dot of its value, and by nothing else: closing the call leaves it empty.</summary>
    [Fact]
    public void ACharacterTheEntryDoesNotTake_IsTypedAlone()
    {
        var (document, caret) = Asked.At("class P { void M(DayOfWeek day) { M|; } }");
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        editor.HandleText("(");
        _ui.Until(() => editor.Completion.IsOpen, "a list");
        editor.Completion.Items[editor.Completion.Selected].Item.Should().Match<CodeCompletionItem>(item => item.Label == "DayOfWeek" && item.Preselect);

        editor.HandleText(")");

        editor.Document.Text.Should().Be("class P { void M(DayOfWeek day) { M(); } }");
    }

    /// <summary>An editor of <paramref name="marked"/> once <paramref name="typed"/> is typed and every question it asked is
    /// answered.</summary>
    private CodeEditorController Answered(string marked, string typed)
    {
        var (document, caret) = Asked.At(marked);
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        foreach (var character in typed)
        {
            editor.HandleText(character.ToString());
            if (editor.Completion.IsLoading) _ui.Until(() => !editor.Completion.IsLoading, $"the answer to '{character}'");
        }
        return editor;
    }

    /// <summary>A date's format opens on the general one, which is Roslyn's advice and nobody's choice.</summary>
    [Theory]
    [InlineData("class P { string S = DateTime.Now.ToString(|); }", "\"%d\"", "class P { string S = DateTime.Now.ToString(\"%d\"); }")]
    [InlineData("class P { string S = DateTime.Now.ToString(|); }", "\"[HH:mm]\"", "class P { string S = DateTime.Now.ToString(\"[HH:mm]\"); }")]
    [InlineData("class P { string S = DateTime.Now.ToString(|); }", "\"\"", "class P { string S = DateTime.Now.ToString(\"\"); }")]
    [InlineData("class P { string S = $\"{DateTime.Now|}\"; }", ":%d", "class P { string S = $\"{DateTime.Now:%d}\"; }")]
    public void ADatesFormat_IsWrittenAsItIsTyped(string marked, string typed, string written) =>
        Answered(marked, typed).Document.Text.Should().Be(written);

    /// <summary>What a string holds is offered as it is typed, and typing on writes nothing else.</summary>
    [Theory]
    [InlineData("DateTime.Now.ToString(|)", "\"yyyy-MM-dd HH:mm:ss.fff\"")]
    [InlineData("DateTime.Now.ToString(|)", "\"dd/MM/yy h:m tt, dddd d. MMMM\"")]
    [InlineData("new System.Text.RegularExpressions.Regex(|)", "@\"^(?<year>\\d{4})-(\\w+|[a-z\\s]*?)\\b.\\1$\"")]
    [InlineData("new System.Text.RegularExpressions.Regex(|)", "@\"(?:\\p{Lu}|\\k<year>)\\.\\(\\[a-z\\]\\)(?!x)(?<=y)\"")]
    [InlineData("new System.Text.RegularExpressions.Regex(|)", "\"^\\\\d+(\\\\s|\\\\\\\\)[^a]{2,3}\\t$\"")]
    public void APattern_IsWrittenAsItIsTyped(string call, string typed) =>
        Answered($"class P {{ object S = {call}; }}", typed).Document.Text.Should().Be($"class P {{ object S = {call.Replace("|", typed, StringComparison.Ordinal)}; }}");

    /// <summary>Whoever types what they mean, whole, is left with it: a keyword a type's capitals spell too, a method whose name is
    /// short, a discard where fields start with an underscore, and a tuple, an array or an anonymous object made where another type is
    /// expected.</summary>
    [Theory]
    [InlineData("class P { int M(bool a) { | } }", "if (a) return 1; else return -1;")]
    [InlineData("class P { | }", "private readonly int A = 1;")]
    [InlineData("class P { | }", "private static readonly object? Gate = null;")]
    [InlineData("class P { bool Is(int a) => true; bool M() { | } }", "return Is(1) && !Is(2);")]
    [InlineData("class P { int Io() => 1; int M() { | } }", "var a = Io() + Io(); return a;")]
    [InlineData("class P { int _known; bool M(object o) => o switch { | }; }", "int => true, _ => false")]
    [InlineData("class P { int _known; void M() { | } }", "_ = 1; _ = M;")]
    [InlineData("class P { int _known; void M(Dictionary<int, int> d) { | } }", "d.TryGetValue(1, out _); var (_, b) = (1, 2);")]
    [InlineData("class P { (int, string) M() { | } }", "return new (1, \"a\");")]
    [InlineData("class P { (int A, string B)? M() { | } }", "return new (1, \"a\");")]
    [InlineData("class P { void M(List<(int, int)> l) { | } }", "l.Add(new (1, 2)); l.Add(new(1, 2));")]
    [InlineData("class P { (int, string)[] M() { | } }", "return new (int, string)[] { (1, \"a\") };")]
    [InlineData("class P { void M(object o) { | } }", "M(new [] { 1, 2 }); M(new { A = 1 });")]
    [InlineData("class P { List<object> All = [|]; }", "new [] { \"a\" }")]
    [InlineData("class P { void M(P p) { } void M(object o) { | } }", "M(new { A = 1 }); M(new P { });")]
    [InlineData("class P { void M(IEnumerable<int> s) { | } }", "s.Aggregate(new { Sum = 0 }, (a, b) => new { Sum = a.Sum + b });")]
    [InlineData("class P { void M(IEnumerable<int> s) { |\n var (a, b) = s; } }", "var x = from i in s select new { i };")]
    [InlineData("|\nclass P { public static P operator +(P a, P b) => a; }", "/// <see cref=\"P\"/>")]
    // Types the file does not import, and names it does not declare yet.
    [InlineData("class P { void M() { | } }", "var a = Encoding.UTF8; var b = Process.GetCurrentProcess(); Color c = Color.Red;")]
    [InlineData("class P { void M() { | } }", "Socket a = null; var b = Assembly.GetExecutingAssembly(); Marshal.SizeOf(1); ImmutableArray<int> c = [];")]
    [InlineData("class P { void M() { | } }", "var a = users.First(u => u.Name == customer.Name); M(cancellationToken);")]
    public void CodeTypedWhole_IsWrittenAsItIsTyped(string marked, string typed) =>
        Answered(marked, typed).Document.Text.Should().Be(marked.Replace("|", typed, StringComparison.Ordinal));

    [Fact]
    public void ADatesFormat_OpensOnTheGeneralOne()
    {
        var editor = Answered("class P { string S = DateTime.Now.ToString(|); }", "\"");

        editor.Completion.Items[editor.Completion.Selected].Item.Label.Should().Be("G");
    }

    /// <summary>A space opens the members an initializer may set, and Enter after it goes to the next line.</summary>
    [Theory]
    [InlineData("class P { int A; int B; P M() => new P {|}; }", " ")]
    [InlineData("class P { int A; int B; P M() => new P { A = 1,|}; }", " ")]
    [InlineData("record P(int A, int B) { P M() => this with { A = 1,|}; }", " ")]
    [InlineData("class P { void M(int a, int b) { M(a,|); } }", " ")]
    public void ALineBrokenAfterASpace_IsBroken(string marked, string typed)
    {
        var editor = Answered(marked, typed);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.LineCount.Should().BeGreaterThan(1);
        editor.Document.Text.ReplaceLineEndings("").Replace(" ", "", StringComparison.Ordinal).Should().Be(marked.Replace("|", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal));
    }

    [Fact]
    public void AMemberOfAnInitializer_IsWrittenOnceItsWordIsTyped()
    {
        var editor = Answered("class P { int Area; int Base; P M() => new P { Area = 1,|}; }", " Ba");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be("class P { int Area; int Base; P M() => new P { Area = 1, Base}; }");
    }

    /// <summary>The operator and the sign are one label, and two entries.</summary>
    [Fact]
    public void AnOperatorAndItsSign_AreBothListed()
    {
        var editor = Answered("class P { void M(TimeSpan a) { var b = a|; } }", ".");

        editor.Completion.Items.Count(match => match.Item.Label == "-").Should().Be(2);
    }

    /// <summary>The space before a word is asked about too, and a word typed before its answer comes is not left without one.</summary>
    [Fact]
    public void AWordTypedAtOnceAfterASpace_IsCompleted()
    {
        var (document, caret) = Asked.At("class P { void M(int value) { var x =|; } }");
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        editor.HandleText(" ");
        editor.HandleText("v");
        editor.Completion.IsLoading.Should().BeTrue("the case is a word typed before the answer");

        _ui.Until(() => editor.Completion.Items.Any(match => match.Item.Label == "value"), "a list with value");
    }

    /// <summary>The backslashes typed are the escape's own, and the string's.</summary>
    [Theory]
    [InlineData("Regex(\"\\\\|\")", "Regex(\"\\\\A\")")]
    [InlineData("Regex(@\"\\|\")", "Regex(@\"\\A\")")]
    [InlineData("Regex(\"|\")", "Regex(\"\\\\A\")")]
    public void AnEscapeOfARegularExpression_IsWrittenOverWhatWasTyped(string marked, string written)
    {
        var editor = Answered($"using System.Text.RegularExpressions;\nclass P {{ object R = new {marked}; }}", "");
        editor.HandleKey(" ", KeyModifiers.Control, KeyboardConvention.Standard, null);
        _ui.Until(() => editor.Completion.Items.Any(match => match.Item.Label == "\\A"), "a list with the escape");
        while (editor.Completion.Items[editor.Completion.Selected].Item.Label != "\\A") editor.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Line(1).Should().Be($"class P {{ object R = new {written}; }}");
    }

    /// <summary>The keyword typed is part of what is written, the body goes under the class it is in, and the caret goes in the
    /// body.</summary>
    [Fact]
    public void AnOverride_IsWrittenWhole()
    {
        var editor = Offered("class Outer\n{\n    class P\n    {\n        |\n    }\n}", "override ToS", "ToString()");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be("class Outer\n{\n    class P\n    {\n        public override string ToString()\n        {\n            return base.ToString();\n        }\n    }\n}");
        editor.Caret.Should().Be(new CodePosition(6, 35));
        editor.Undo();
        editor.Document.Text.Should().Contain("        override ToS\n");
    }

    /// <summary>Roslyn indents by four spaces a level, and the file as it is indented: the body goes a step under its method, the
    /// step being the editor's.</summary>
    [Theory]
    [InlineData("class P\n{\n\t|\n}", false, 4, "class P\n{\n\tpublic override string ToString()\n\t{\n\t\treturn base.ToString();\n\t}\n}")]
    [InlineData("class O\n{\n\tclass P\n\t{\n\t\t|\n\t}\n}", false, 4, "class O\n{\n\tclass P\n\t{\n\t\tpublic override string ToString()\n\t\t{\n\t\t\treturn base.ToString();\n\t\t}\n\t}\n}")]
    [InlineData("class P\n{\n  |\n}", true, 2, "class P\n{\n  public override string ToString()\n  {\n    return base.ToString();\n  }\n}")]
    public void AnOverride_IsIndentedAsItsFile(string marked, bool spaces, int width, string written)
    {
        var editor = Offered(marked, "override ToS", "ToString()", item => item.Snippet is not null, new IndentedCSharp(CodeLanguages.CSharp.Rules with { InsertSpaces = spaces, IndentWidth = width }));

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be(written);
        editor.Document.Line(editor.Caret.Line)[..editor.Caret.Column].Should().EndWith("return base.ToString();");
    }

    /// <summary>Enter before the method is known waits for it, and the view hears of the edit it did not make.</summary>
    [Fact]
    public void AnOverride_AcceptedBeforeItIsKnown_IsWrittenWhole()
    {
        var editor = Offered("class P\n{\n    |\n}", "override ToS", "ToString()", _ => true);
        editor.Completion.Items[editor.Completion.Selected].Item.Snippet.Should().BeNull("the case is an Enter before the answer");
        var heard = 0;
        editor.Completion.AcceptedLate += () => heard++;

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);
        editor.Document.Text.Should().Contain("    override ToS\n");
        _ui.Until(() => heard > 0, "the method");

        editor.Document.Text.Should().Be("class P\n{\n    public override string ToString()\n    {\n        return base.ToString();\n    }\n}");
    }

    /// <summary>The types a method names may need a <c>using</c>, at the top of the file: it is written with the method, in one step.</summary>
    [Fact]
    public void AnOverrideOfTypesNotImported_IsWrittenWithTheirUsings()
    {
        const string marked = "class P : System.Text.Json.Serialization.JsonConverter<int>\n{\n    |\n}";
        var editor = Offered(marked, "override Rea",
            "Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)", item => item.Snippet is not null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be("using System.Text.Json;\n\nclass P : System.Text.Json.Serialization.JsonConverter<int>\n{\n    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)\n    {\n        throw new NotImplementedException();\n    }\n}");
        editor.Document.Line(editor.Caret.Line)[..editor.Caret.Column].Should().EndWith("throw new NotImplementedException();");
        editor.Undo();
        editor.Document.Text.Should().Be(marked.Replace("|", "override Rea", StringComparison.Ordinal));
    }

    /// <summary>A name the file does not import brings its <c>using</c>, wherever the file has them, and the list opens on it as on any
    /// other: typed whole, it is accepted for what it writes above.</summary>
    [Theory]
    [InlineData("class P { void M() { | } }", "using System.Text.Json;\n\nclass P { void M() { JsonSerializer } }")]
    [InlineData("using System;\nusing System.Xml;\n\nclass P { void M() { | } }", "using System;\nusing System.Text.Json;\nusing System.Xml;\n\nclass P { void M() { JsonSerializer } }")]
    [InlineData("using System;\n|", "using System;\nusing System.Text.Json;\nJsonSerializer")]
    [InlineData("|", "using System.Text.Json;\n\nJsonSerializer")]
    public void ATypeThatIsNotImported_IsWrittenWithItsUsing(string marked, string written)
    {
        foreach (var typed in new[] { "JsonSer", "JsonSerializer" })
        {
            var editor = Offered(marked, typed, "JsonSerializer", item => item.AdditionalEdits is not null);

            editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

            editor.Document.Text.Should().Be(written);
            editor.Document.Line(editor.Caret.Line)[..editor.Caret.Column].Should().EndWith("JsonSerializer");
            editor.Undo();
            editor.Document.Text.Should().Be(marked.Replace("|", typed, StringComparison.Ordinal));
        }
    }

    /// <summary>With what is written away from the caret, the code compiles as soon as the statement is finished: a type and an
    /// extension method whose namespace nobody imported, a method to override that names some, and an <c>await</c> where nothing
    /// was <c>async</c>.</summary>
    [Theory]
    [InlineData("class P { string M() { return |; } }", "JsonSer", "JsonSerializer", ".Serialize(1)")]
    [InlineData("class P { object M(int[] a) { return a|; } }", ".ToImm", "ToImmutableArray<>", "()")]
    [InlineData("abstract class P : System.Text.Json.Serialization.JsonConverter<int>\n{\n    |\n}", "override Rea",
        "Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)", "")]
    [InlineData("class P\n{\n    void M(Task t)\n    {\n        |\n    }\n}", "aw", "await", " t;")]
    public async Task WhatIsAccepted_Compiles(string marked, string typed, string label, string rest)
    {
        var editor = Offered(marked, typed, label, item => item.AdditionalEdits is not null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        var written = editor.Document.Text.Insert(editor.Document.OffsetOf(editor.Caret), rest);
        var read = await _file.ReadAsync(CodeDocument.FromText(written), default);
        var compilation = await read.Project.GetCompilationAsync();
        compilation!.GetDiagnostics()
            // The project is a program's, and what is written here is a file of it.
            .Where(said => said.Severity == DiagnosticSeverity.Error && said.Id != "CS5001").Should().BeEmpty(written);
    }

    /// <summary>⌃Space before the first letter opens the list too, where the <c>using</c> itself goes.</summary>
    [Theory]
    [InlineData("using System;\n|", "using System;\nusing System.Text.Json;\nJsonSerializer")]
    [InlineData("using System;\n|\nclass P;", "using System;\nusing System.Text.Json;\nJsonSerializer\nclass P;")]
    [InlineData("|", "using System.Text.Json;\n\nJsonSerializer")]
    public void ATypeThatIsNotImported_OfAListOpenedBeforeItsName_HasItsUsingAboveIt(string marked, string written)
    {
        var editor = Answered(marked, "");
        editor.HandleKey(" ", KeyModifiers.Control, KeyboardConvention.Standard, null);
        _ui.Until(() => editor.Completion.IsOpen, "the list");
        foreach (var character in "JsonSerializer") editor.HandleText(character.ToString());
        _ui.Until(() => editor.Completion.Items[editor.Completion.Selected].Item is { Label: "JsonSerializer", AdditionalEdits: not null }, "its using");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be(written);
    }

    /// <summary>The <c>async</c> of one method is no other caret's, whose method is another.</summary>
    [Theory]
    [InlineData("class P\n{\n    void M(Task t) { | }\n    void N(Task u) { | }\n}", "class P\n{\n    async Task M(Task t) { await }\n    void N(Task u) { await }\n}")]
    [InlineData("class P\n{\n    Action A = () => |;\n    Action<int> B = given => |;\n}", "class P\n{\n    Action A = async () => await;\n    Action<int> B = given => await;\n}")]
    public void AnAwaitAtTwoCarets_LeavesTheOtherMethodAsItIs(string marked, string written)
    {
        var (first, caret) = Asked.At(marked);
        var (document, other) = Asked.At(first.Text);
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selections = [new CodeRange(caret), new CodeRange(other)];
        foreach (var character in "aw") editor.HandleText(character.ToString());
        _ui.Until(() => editor.Completion.Items.Any(match => match.Item.Label == "await"), "a list with await");
        while (editor.Completion.Items[editor.Completion.Selected].Item.Label != "await") editor.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);
        _ui.Until(() => !editor.Completion.IsOpen, "what it writes");

        editor.Document.Text.Should().Be(written);
    }

    /// <summary>A server cuts a long list, the types nobody imported first, and a word is typed before it answers again: the type is
    /// what was typed.</summary>
    [Theory]
    [InlineData("XmlWriter.")]
    [InlineData("Contract.")]
    [InlineData("SwitchExpression ")]
    public void ANameTypedWhole_BeforeTheListHoldsIt_IsWrittenAsItIsTyped(string typed)
    {
        const string usings = "using System.Reflection;\nusing System.Runtime.CompilerServices;\nusing System.Diagnostics;\n";
        var (document, caret) = Asked.At(usings + "class P { void M() { | } }");
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(new CutShort(_file));
        editor.Selection = new CodeRange(caret);
        editor.HandleText(typed[..1]);
        _ui.Until(() => editor.Completion.IsOpen, "the first answer");

        foreach (var character in typed[1..]) editor.HandleText(character.ToString());

        editor.Document.Line(3).Should().Be($"class P {{ void M() {{ {typed} }} }}");
    }

    /// <summary>A server's list of its first letter, with nothing of what the file does not import, and no other answer yet.</summary>
    private sealed class CutShort(CSharpFile file) : ICodeCompletionProvider
    {
        private bool _asked;

        public async Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context, CancellationToken cancellation)
        {
            if (_asked) await Task.Delay(Timeout.Infinite, cancellation);
            _asked = true;
            var list = await file.CompleteAsync(document, position, context, cancellation);
            return new CodeCompletionList([.. list.Items.Where(item => item.Detail is null)], IsIncomplete: true);
        }
    }

    /// <summary>What is imported is not imported again, and a name typed by hand changes no other line.</summary>
    [Fact]
    public void ANameTyped_ImportsNothingByItself()
    {
        const string code = "class P { void M() { | } }";

        Answered(code, "JsonSerializer.Serialize(1); ").Document.Text.Should().Be("class P { void M() { JsonSerializer.Serialize(1);  } }");
    }

    /// <summary><c>await</c> in a method that is not <c>async</c> makes it one.</summary>
    [Fact]
    public void AnAwait_MakesItsMethodAsync()
    {
        var editor = Offered("class P\n{\n    void M(Task t)\n    {\n        |\n    }\n}", "aw", "await", item => item.AdditionalEdits is not null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be("class P\n{\n    async Task M(Task t)\n    {\n        await\n    }\n}");
        editor.Caret.Should().Be(new CodePosition(4, 13));
    }

    /// <summary>A call that starts on a line above has its <c>await</c> there.</summary>
    [Fact]
    public void AnAwaitAfterACallOfTwoLines_GoesBeforeIt()
    {
        var editor = Offered("class P\n{\n    async Task M(HttpClient c)\n    {\n        c\n            .GetAsync(\"\")|\n    }\n}", ".aw", "await", item => item.AdditionalEdits is not null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Line(4).Should().Be("        await c");
        editor.Document.Line(5).Should().Be("            .GetAsync(\"\")");
    }

    /// <summary>A parenthesis typed after a method to override would go in the body written, where the caret is left.</summary>
    [Fact]
    public void ACharacterAfterAMemberWrittenWhole_IsTypedAlone()
    {
        var editor = Offered("class P\n{\n    |\n}", "override ToString", "ToString()", item => item.Snippet is not null);

        editor.HandleText("(");

        editor.Document.Text.Should().StartWith("class P\n{\n    override ToString(");
    }

    /// <summary><c>await</c> typed after a call goes before it.</summary>
    [Fact]
    public void AnAwaitAfterACall_GoesBeforeIt()
    {
        var editor = Offered("class P\n{\n    async Task M(HttpClient client)\n    {\n        client.GetAsync(\"\")|\n    }\n}", ".aw", "await");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Line(4).Should().Be("        await client.GetAsync(\"\")");
    }

    [Fact]
    public void AnElementOfADocumentationComment_PutsTheCaretInIt()
    {
        // An element of a comment has no signature to say.
        var editor = Offered("/// <summary>|</summary>\nclass P { }", "<", "see", item => item.Snippet is not null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);
        editor.HandleText("P");

        editor.Document.Text.Should().StartWith("/// <summary><see cref=\"P\"/></summary>");
    }

    /// <summary>A dollar and a brace are a snippet's syntax, and a default the code was written with is not.</summary>
    [Fact]
    public void WhatAnEntryWrites_IsWrittenAsItIs()
    {
        var editor = Offered("class A { public virtual void M(string s = \"$1 } \\\\ ${2}\") { } }\nclass B : A\n{\n    |\n}", "override M", "M(string s = \"$1 } \\\\ ${2}\")");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Contain("    public override void M(string s = \"$1 } \\\\ ${2}\")\n    {\n        base.M(s);\n    }\n");
    }
}
