using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What a question is answered, entry by entry.</summary>
public class CSharpCompletionTests
{
    private readonly CSharpFile _file = new CSharpProject().File("Program.cs");

    [Theory]
    [InlineData("class P { void M(string s) { s.| } }", "Length", CodeCompletionKind.Property)]
    [InlineData("class P { void M(string s) { s.| } }", "Substring", CodeCompletionKind.Method)]
    [InlineData("class P { void M(string s) { s.| } }", "Select<>", CodeCompletionKind.Method)]
    [InlineData("class P { void M(string s) { D| } }", "DateTime", CodeCompletionKind.Struct)]
    [InlineData("class P { void M(string s) { D| } }", "DayOfWeek", CodeCompletionKind.Enum)]
    [InlineData("class P { void M(string s) { s| } }", "s", CodeCompletionKind.Variable)]
    [InlineData("class P { void M(string s) { s| } }", "string", CodeCompletionKind.Keyword)]
    [InlineData("class P { void M(string s) { S| } }", "System", CodeCompletionKind.Module)]
    [InlineData("class P { DayOfWeek Day = DayOfWeek.| }", "Friday", CodeCompletionKind.EnumMember)]
    [InlineData("class P<TShape> { T| }", "TShape", CodeCompletionKind.TypeParameter)]
    [InlineData("class P { IDisposable M() { I| } }", "IDisposable", CodeCompletionKind.Interface)]
    public async Task AnEntry_IsOfTheKindOfWhatItNames(string code, string label, CodeCompletionKind kind) =>
        (await _file.TypedAsync(code)).The(label).Kind.Should().Be(kind);

    /// <summary>Roslyn answers a letter TYPED only when it starts its word: a list asked for after another has closed is asked
    /// inside one.</summary>
    [Theory]
    [InlineData("class P { void M(string s) { s.Sub| } }", "Substring")]
    [InlineData("class P { void M(string s) { DateT| } }", "DateTime")]
    public async Task ALetterInsideItsWord_AsksForThePlace(string code, string label)
    {
        (await _file.TypedAsync(code)).Labels().Should().Contain(label);
        (await _file.InvokedAsync(code)).Labels().Should().Contain(label);
    }

    [Theory]
    [InlineData("class P { string na| }")]
    [InlineData("class P { void M() { var va| } }")]
    [InlineData("class P { string S = \"te|\"; }")]
    [InlineData("class P { } // te|")]
    [InlineData("class P { void M(int a) { M(| } }")]
    [InlineData("class P { void M(int[] a) { a[| } }")]
    [InlineData("class P { void M(int a) { M( | } }")]
    [InlineData("class P { void M(int a, int b) { M(a, | } }")]
    [InlineData("class P { void M(int[] a) { a[ | } }")]
    [InlineData("[Obsolete(\"\", |]\nclass P { }")]
    [InlineData("class P { void M(int a) { a = 1 | } }")]
    public async Task WhereNothingIsToBeSaid_NoListOpens(string code) =>
        (await _file.TypedAsync(code)).Items.Should().BeEmpty();

    [Fact]
    public async Task AnEntry_ReplacesItsWord_AndSortsAsRoslynSorts()
    {
        var item = (await _file.InvokedAsync("class P\n{\n    void M(string s) { s.Subs| }\n}")).The("Substring");

        item.Replacing.Should().Be(new CodeRange(new CodePosition(2, 25), new CodePosition(2, 29)));
        item.SortText.Should().Be("Substring");
        item.InsertText.Should().BeNull("the label is what goes in");
    }

    /// <summary>A generic name shows its brackets and writes its name: what goes between them is typed.</summary>
    [Fact]
    public async Task AGenericName_WritesTheNameAlone()
    {
        var item = (await _file.InvokedAsync("class P { void M() { Lis| } }")).The("List<>");

        item.InsertText.Should().Be("List");
        item.FilterText.Should().Be("List");
        item.CommitCharacters.Should().Contain('<');
    }

    [Fact]
    public async Task WhatIsExpected_IsPreselected()
    {
        var list = await _file.InvokedAsync("class P { void M(DayOfWeek day) { if (day == |) { } } }");

        list.Items.Where(item => item.Preselect).Select(item => item.Label).Should().Equal("DayOfWeek");
    }

    /// <summary>A character typed opens a list where the place says what it wants, and the entry it wants is the one selected.</summary>
    [Theory]
    [InlineData("class P { void M(DayOfWeek day) { M(| } }", "DayOfWeek")]
    [InlineData("class P { void M(Dictionary<DayOfWeek, int> days) { days[| } }", "DayOfWeek")]
    [InlineData("class P { void M(bool b, DayOfWeek day) { M(true, | } }", "DayOfWeek")]
    [InlineData("class P { void M(DayOfWeek day) { switch (day) { case | } } }", "DayOfWeek")]
    [InlineData("class P { DayOfWeek Day = | }", "DayOfWeek")]
    [InlineData("class P { P M() { return new | } }", "P")]
    public async Task WhereSomethingIsExpected_AListOpensOnIt(string code, string expected)
    {
        var list = await _file.TypedAsync(code);

        list.Items.Where(item => item.Preselect).Select(item => item.Label).Should().Equal(expected);
    }

    /// <summary>C# makes no tuple with <c>new</c> and its type, so the type expected there is not one to offer.</summary>
    [Fact]
    public async Task AfterNew_ATuplesType_IsNotOffered()
    {
        const string code = "class P { (int, string) M() { return new | } }";

        (await _file.TypedAsync(code)).Items.Should().BeEmpty("the space opens a list for the type expected, and there is none to write");
        (await _file.InvokedAsync(code)).Labels().Should().Contain("DateTime").And.NotContain(label => label.StartsWith('('));
    }

    /// <summary>A documentation comment names an operator by its signature, and accepting it writes that.</summary>
    [Fact]
    public async Task ACref_NamesAnOperatorToo()
    {
        var list = await _file.InvokedAsync("/// <see cref=\"|\"/>\nclass P { public static P operator +(P a, P b) => a; }");

        list.Labels().Should().Contain("DateTime");
        list.Items.Single(item => item.Label == "operator +(P, P)").InsertText.Should().BeNull();
    }

    [Theory]
    [InlineData("/// <|\nclass P { }", "example")]
    [InlineData("class P\n{\n    /// <param |\n    void M(int count) { }\n}", "name")]
    [InlineData("class P\n{\n    /// <param name=\"|\n    void M(int count) { }\n}", "count")]
    [InlineData("#|", "region")]
    [InlineData("class P { void M() { global::| } }", "System")]
    [InlineData("class P { unsafe void M(DateTime* day) { day->| } }", "Year")]
    [InlineData("class P { int A { get; set; } P M() => new P { | }; }", "A")]
    [InlineData("class P { int A { get; set; } int B { get; set; } P M() => new P { A = 1, | }; }", "B")]
    public async Task ACharacterThatOpensAList_OpensRoslyns(string code, string label)
    {
        _file.TriggerCharacters.Should().Contain(Asked.Before(code));

        (await _file.TypedAsync(code)).Labels().Should().Contain(label);
    }

    /// <summary>In <c>list.Select(x</c> the word may be a new parameter's name: a space after it ends the name, and must not turn
    /// it into the first type that starts with x.</summary>
    [Fact]
    public async Task WhereANameMayBeDeclared_NoCharacterAcceptsAnEntry()
    {
        var naming = await _file.InvokedAsync("class P { void M(List<int> l) { l.Select(x|); } }");
        var saying = await _file.InvokedAsync("class P { void M(List<int> l) { l.Add(x|); } }");

        naming.Items.Should().NotBeEmpty().And.OnlyContain(item => item.CommitCharacters == null);
        saying.Items.Should().NotBeEmpty().And.Contain(item => item.CommitCharacters!.Contains('.'));
    }

    /// <summary><c>await</c> is offered wherever it means something, and what it writes at the caret is the entry's: what goes on another
    /// line, or on the method it is in, is written away from it.</summary>
    [Theory]
    [InlineData("class P\n{\n    async Task M(HttpClient c)\n    {\n        c.GetAsync(\"\").aw|\n    }\n}", "await c.GetAsync(\"\")")]
    [InlineData("class P\n{\n    async Task M(HttpClient c)\n    {\n        c\n            .GetAsync(\"\").aw|\n    }\n}", "", "4:8-4:8 await ")]
    [InlineData("class P\n{\n    async Task M(Task t)\n    {\n        aw|\n    }\n}", "await")]
    [InlineData("class P\n{\n    void M(Task t)\n    {\n        aw|\n    }\n}", "await", "2:4-2:4 async ", "2:4-2:8 Task")]
    [InlineData("class P\n{\n    int M(Task t)\n    {\n        aw|\n    }\n}", "await", "2:4-2:4 async ", "2:4-2:7 Task<int>")]
    [InlineData("class P\n{\n    void M(Task t)\n    {\n        t.aw|\n    }\n}", "", "2:4-2:4 async ", "2:4-2:8 Task", "4:8-4:8 await ")]
    [InlineData("class P { async Task M(Task t) { t.aw| } }", "await t")]
    [InlineData("class P { Action A = () => aw|; }", "await", "0:21-0:21 async ")]
    [InlineData("class P { void M(Task t) { aw| } }", "await", "0:10-0:10 async ", "0:10-0:14 Task")]
    public async Task Await_IsOffered_WithWhatItTakes(string code, string written, params string[] away)
    {
        var item = (await _file.InvokedAsync(code)).The("await");

        var resolved = await _file.ResolveAsync(item, default);

        (resolved.InsertText ?? resolved.Label).Should().Be(written);
        (resolved.AdditionalEdits ?? []).Select(Said).Should().Equal(away);
    }

    private static string Said(CodeTextEdit edit) =>
        $"{edit.Range.Start.Line}:{edit.Range.Start.Column}-{edit.Range.End.Line}:{edit.Range.End.Column} {edit.Text}";

    /// <summary>A conversion goes before what the dot follows, as <c>await</c> does, and an operator in the dot's place.</summary>
    [Theory]
    [InlineData("class P { void M(int[] a) { var b = a.Length.|; } }", "(byte)", "((byte)a.Length)")]
    [InlineData("class P\n{\n    void M(int[] a)\n    {\n        var b = a\n            .Length\n            .|;\n    }\n}", "(byte)", ")")]
    [InlineData("class P { void M(TimeSpan a) { var b = a.|; } }", "+", " + $0", "+a$0")]
    [InlineData("class P\n{\n    void M(TimeSpan a)\n    {\n        var b = a\n            .|;\n    }\n}", "+", "+ $0")]
    public async Task AnOperator_IsOffered_WhereItCanBeWritten(string code, string label, params string[] written)
    {
        var said = new List<string?>();
        foreach (var item in (await _file.TypedAsync(code)).Items.Where(item => item.Label == label))
        {
            var resolved = await _file.ResolveAsync(item, default);
            said.Add(resolved.Snippet?.Body ?? resolved.InsertText);
        }

        said.Should().Equal(written);
    }

    /// <summary>What a pattern is made of is written as the string it is in writes it, and is found by what is typed.</summary>
    [Theory]
    [InlineData("\"\\\\|\"", "\\A", "\\\\A")]
    [InlineData("@\"\\|\"", "\\A", "\\A")]
    [InlineData("\"|\"", "\\d", "\\\\d")]
    [InlineData("@\"|\"", "\\d", "\\d")]
    public async Task AnEntryOfARegularExpression_WritesItsText(string pattern, string label, string written)
    {
        var item = (await _file.InvokedAsync($"class P {{ object R = new System.Text.RegularExpressions.Regex({pattern}); }}")).The(label);

        item.InsertText.Should().Be(written);
        item.FilterText.Should().Be(written);
        item.Detail.Should().NotBeNullOrEmpty("the words beside it say what it is");
        var resolved = await _file.ResolveAsync(item, default);
        resolved.InsertText.Should().Be(written);
        resolved.Detail.Should().Be(item.Detail, "it has no signature");
        resolved.Documentation.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task AGroupOfARegularExpression_PutsTheCaretInIt()
    {
        var item = (await _file.InvokedAsync("class P { object R = new System.Text.RegularExpressions.Regex(@\"a|\"); }")).The("(?<  name  >  subexpression  )");

        item.Snippet!.Body.Should().Be("(?<$0>)");
        item.CommitCharacters.Should().BeNull("what is typed next would go in the group");
    }

    /// <summary>Roslyn's own snippets say what they write where a type says its namespace, and the editor has its own.</summary>
    [Fact]
    public async Task RoslynsSnippets_AreNotOffered()
    {
        (await _file.InvokedAsync("class P { void M() { c| } }")).Labels().Should().NotContain("cw");
        (await _file.InvokedAsync("class P { void M(int[] a) { a.| } }")).Labels().Should().NotContain("foreach");
    }

    /// <summary>A type the file does not import is offered with its namespace beside it, after every name the file has, and once
    /// selected says the <c>using</c> it writes.</summary>
    [Fact]
    public async Task ATypeThatIsNotImported_IsOfferedAfterWhatIs_WithItsUsing()
    {
        const string word = "class P { void M() { Json| } }";
        var list = await _file.InvokedAsync(word);
        var item = list.The("JsonSerializer");
        item.Detail.Should().Be("System.Text.Json");
        item.WrittenOnceResolved.Should().BeTrue();
        item.AdditionalEdits.Should().BeNull("a word has three thousand of them, and each is made for the one selected");
        item.CommitCharacters.Should().BeNull();
        list.Items.Where(other => other.Detail is null).Should().NotBeEmpty()
            .And.OnlyContain(other => string.CompareOrdinal(other.SortText, item.SortText) < 0);

        var resolved = await _file.ResolveAsync(item, default);

        resolved.Detail.Should().Be("System.Text.Json", "it is what is written, and what tells it from another of its name");
        resolved.Documentation.Should().StartWith("class System.Text.Json.JsonSerializer\n");
        (resolved.InsertText ?? resolved.Label).Should().Be("JsonSerializer");
        resolved.AdditionalEdits.Should().ContainSingle().Which.Text.Should().StartWith("using System.Text.Json;\n");

        var imported = (await _file.InvokedAsync("using System.Text.Json;\n" + word)).The("JsonSerializer");
        imported.Detail.Should().BeNull();
        imported.WrittenOnceResolved.Should().BeFalse();
    }

    /// <summary>Roslyn keeps one entry for a type no file imported, for every list of the process, and the last list's place is on
    /// it. An entry is written where its own list was asked, whatever another person's editor asked since.</summary>
    [Theory]
    [InlineData("class LongerThanTheFirst { void M() { } } class AndPastItsEnd { void M() { Json| } }")]
    [InlineData("Json|")]
    public async Task AnEntryOfAnEarlierList_IsWrittenWhereItWasAsked(string since)
    {
        const string word = "class P { void M() { Json| } }";
        var project = new CSharpProject();
        var file = project.File("Program.cs");
        var item = (await file.InvokedAsync(word)).The("JsonSerializer");
        (await project.Fork().File("Program.cs").InvokedAsync(since)).Labels().Should().Contain("JsonSerializer");

        var resolved = await file.ResolveAsync(item, default);

        resolved.Replacing.Should().Be(new CodeRange(new CodePosition(0, 21), new CodePosition(0, 25)));
        resolved.AdditionalEdits.Should().ContainSingle().Which.Text.Should().StartWith("using System.Text.Json;\n");
        (await file.InvokedAsync(word)).Labels().Should().Contain("JsonSerializer", "what throws inside Roslyn offers nothing more");
    }

    /// <summary>A name typed whole is its own type's, and a server's list, cut short, leaves out the ones the file does not import: no
    /// character takes an entry that one of them begins, unless the place wants it.</summary>
    [Theory]
    [InlineData("X|", "XmlWriterTraceListener")]
    [InlineData("Con|", "ContractHelper")]
    [InlineData("Sw|", "SwitchExpressionException")]
    public async Task AnEntryThatATypeNotImportedBegins_IsTakenByNoCharacter(string word, string label)
    {
        const string usings = "using System.Reflection;\nusing System.Runtime.CompilerServices;\nusing System.Diagnostics;\n";
        var list = await _file.InvokedAsync($"{usings}class P {{ void M() {{ {word} }} }}");
        list.Items.Should().Contain(item => item.Detail != null && item.Label.Length > 2 && label.StartsWith(item.Label, StringComparison.Ordinal), "the case is a type that begins it");

        list.The(label).CommitCharacters.Should().BeNull();
        list.The("Convert").CommitCharacters.Should().Contain('.');
    }

    /// <summary>One name in two namespaces is two entries.</summary>
    [Fact]
    public async Task ANameOfTwoNamespaces_IsOfferedForEach()
    {
        var timers = (await _file.InvokedAsync("class P { void M() { Time| } }")).Items.Where(item => item.Label == "Timer");

        timers.Select(item => item.Detail).Should().Contain("System.Timers").And.OnlyHaveUniqueItems();
    }

    /// <summary>An extension method of a namespace not imported is a member too.</summary>
    [Fact]
    public async Task AnExtensionMethodThatIsNotImported_IsOffered_WithItsUsing()
    {
        var item = (await _file.TypedAsync("class P { void M(int[] a) { a.| } }")).The("ToImmutableArray<>");

        item.Detail.Should().Be("System.Collections.Immutable");
        (await _file.ResolveAsync(item, default)).AdditionalEdits.Should().ContainSingle().Which.Text.Should().StartWith("using System.Collections.Immutable;\n");
    }

    [Fact]
    public async Task AnEntrySelected_SaysItsSignatureAndItsDocumentation()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", """
            public class Circle
            {
                /// <summary>How far it reaches from its centre.</summary>
                public double Radius { get; set; }
            }
            """);
        var file = project.File("Program.cs");
        var item = (await file.TypedAsync("class P { void M(Circle c) { c.| } }")).The("Radius");
        item.Documentation.Should().BeNull("four hundred of them are not read for the one selected");

        var resolved = await file.ResolveAsync(item, default);

        resolved.Detail.Should().Be("double Circle.Radius { get; set; }");
        resolved.Documentation.Should().Be("How far it reaches from its centre.");
        resolved.InsertText.Should().BeNull();
        resolved.Snippet.Should().BeNull();
        (await file.ResolveAsync(new CodeCompletionItem("Mine"), default)).Should().Be(new CodeCompletionItem("Mine"),
            "an entry of another provider is that provider's");
    }

    [Fact]
    public async Task AQuestionNobodyWaitsFor_Ends()
    {
        using var asked = new CancellationTokenSource();
        await asked.CancelAsync();

        var asking = () => _file.InvokedAsync("class P { S| }", asked.Token);

        await asking.Should().ThrowAsync<OperationCanceledException>();
        (await _file.InvokedAsync("class P { S| }")).Labels().Should().Contain("String");
    }
}
