using eQuantic.UI.Code;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>A page's half of a code server over the server's, with nothing between them but HTTP: what an editor is answered, and what
/// it sends for it (#2937).</summary>
public class ServedCodeTests
{
    private static readonly CodeCompletionContext Typing =
        new(CodeCompletionTrigger.Typing, CodeLanguages.CSharp) { Character = 'S' };

    /// <summary>The text with the caret where the bar is.</summary>
    private static (CodeDocument Document, CodePosition Caret) At(string text)
    {
        var at = text.IndexOf('|');
        var document = CodeDocument.FromText(text.Remove(at, 1));
        return (document, document.PositionOf(at));
    }

    private static Task<CodeCompletionList> ListAsync(ServedCode code, string text)
    {
        var (document, caret) = At(text);
        return code.CompleteAsync(document, caret, Typing, CancellationToken.None);
    }

    [Fact]
    public async Task OpeningSaysTheCharactersThatOpenAList_BeforeAnyIsTyped()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save") { TriggerCharacters = ['.', '#'] });
        var (code, line) = await app.OpenAsync();

        SpinWait.SpinUntil(() => code.TriggerCharacters.Count > 0, TimeSpan.FromMinutes(1));

        code.TriggerCharacters.Should().Equal('.', '#');
        code.SignatureTriggerCharacters.Should().BeEmpty();
        line.Sent.Should().ContainSingle().Which.Question.Ask.Should().Be(CodeAsk.Opening);
    }

    [Fact]
    public async Task AListCrosses_AsItsProviderMadeIt()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save", "SaveChanges", "Load")
        {
            Written = item => item.Label == "SaveChanges"
                ? item with
                {
                    SortText = "a", Preselect = true, Detail = "Task", FilterText = "SaveIt", InsertText = "SaveChanges()",
                    Replacing = new CodeRange(new CodePosition(0, 2), new CodePosition(0, 3)), CommitCharacters = null,
                }
                : item,
        });
        var (code, _) = await app.OpenAsync();

        var list = await ListAsync(code, "a.S|");

        list.IsIncomplete.Should().BeFalse();
        list.Items.Should().BeEquivalentTo(new[]
        {
            // Sorted by its own label, which is what an entry with no text to sort by is sorted by.
            new CodeCompletionItem("Save", CodeCompletionKind.Method) { CommitCharacters = [' ', '('] },
            new CodeCompletionItem("SaveChanges", CodeCompletionKind.Method)
            {
                SortText = "a", Preselect = true, Detail = "Task", FilterText = "SaveIt", InsertText = "SaveChanges()",
                Replacing = new CodeRange(new CodePosition(0, 2), new CodePosition(0, 3)), WrittenOnceResolved = true,
            },
        }, options => options.WithStrictOrdering(), "what the word does not match is left where it is, and the rest is told whole");
    }

    [Fact]
    public async Task AnEntryIsResolved_ByTheOneItsProviderListed()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Load", "Save", "SaveChanges"));
        var (code, line) = await app.OpenAsync();
        var first = await ListAsync(code, "a.S|");
        var second = await ListAsync(code, "a.Sa|");

        var item = await code.ResolveAsync(first.Items[1], CancellationToken.None);
        var ofAnother = await code.ResolveAsync(second.Items[0], CancellationToken.None);
        var asked = line.Sent.Count;
        var unlisted = await code.ResolveAsync(new CodeCompletionItem("Other"), CancellationToken.None);

        item.Documentation.Should().Be("What SaveChanges does.");
        ofAnother.Documentation.Should().Be("What Save does.");
        unlisted.Should().Be(new CodeCompletionItem("Other"));
        line.Sent.Should().HaveCount(asked, "an entry the server never listed is not asked about");
    }

    [Fact]
    public async Task WhatAnEntryWrites_KeepsItsStops_InTheListAndOnceResolved()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save", "SaveChanges")
        {
            Written = item => item.Label == "Save" ? item with { Snippet = CodeSnippet.Parse("Save($1);$0") } : item,
            Resolved = item => item with { Snippet = CodeSnippet.Parse("SaveChanges(${1:all});$0") },
        });
        var (code, _) = await app.OpenAsync();
        static string Written(CodeCompletionItem item)
        {
            var editor = new CodeEditorController("");
            editor.InsertSnippet(item.Snippet!);
            return editor.Document.Text;
        }

        var list = await ListAsync(code, "a.S|");
        var resolved = await code.ResolveAsync(list.Items[1], CancellationToken.None);

        Written(list.Items[0]).Should().Be("Save();");
        Written(resolved).Should().Be("SaveChanges(all);");
    }

    [Fact]
    public async Task AnEntryAskedOfAnotherInstance_IsNeverAnothersEntry()
    {
        await using var one = await CodeServerApp.ServingAsync(_ => new NamesProvider("Load", "Save"));
        await using var other = await CodeServerApp.ServingAsync(_ => new NamesProvider("Load", "Save"));
        var (code, line) = await one.OpenAsync();
        var saves = await ListAsync(code, "a.S|");
        line.Client = other.Client;
        var loads = await ListAsync(code, "a.L|");

        // Each instance was asked for one list, and this one never had the first.
        (await code.ResolveAsync(saves.Items[0], CancellationToken.None)).Should().Be(saves.Items[0], "nothing more is known of it there");
        (await code.ResolveAsync(loads.Items[0], CancellationToken.None)).Documentation.Should().Be("What Load does.");
    }

    [Fact]
    public async Task AnEntryWithNothingToWriteYet_FailsWhenItsListIsGone()
    {
        await using var before = await CodeServerApp.ServingAsync(_ => new NamesProvider("SaveChanges"));
        await using var after = await CodeServerApp.ServingAsync(_ => new NamesProvider("SaveChanges"));
        var (code, line) = await before.OpenAsync();
        var list = await ListAsync(code, "a.S|");
        line.Client = after.Client;

        await FluentActions.Awaiting(() => code.ResolveAsync(list.Items[0], CancellationToken.None)).Should()
            .ThrowAsync<InvalidOperationException>("its label is not what it writes").WithMessage("*'SaveChanges'*");
    }

    [Fact]
    public async Task EveryQuestion_IsAnsweredByItsContract()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        var (code, _) = await app.OpenAsync();
        var (document, caret) = At("class Pad\n{\n    int Cou|nt;\n}");
        var name = new CodeRange(new CodePosition(2, 8), new CodePosition(2, 13));

        (await code.HoverAsync(document, caret, default)).Should().Be(new CodeHover(name, "    int Count;"));
        (await code.SignatureHelpAsync(document, caret, new CodeSignatureContext(CodeSignatureTrigger.Invoked), default))!
            .Signatures.Should().ContainSingle().Which.Label.Should().Be("Add(int a) Invoked");
        (await code.DefinitionsAsync(document, caret, CodeDefinitionKind.Definition, default)).Should().Equal(new CodeLocation(name));
        (await code.ReferencesAsync(document, caret, default)).Should().Equal(new CodeLocation(name), new CodeLocation(new CodeRange(document.End)));
        (await code.SymbolsAsync(document, default)).Should().ContainSingle().Which.Name.Should().Be("class Pad");
        (await code.FoldsAsync(document, default)).Should().Equal(new CodeFold(0, 3));
        code.SignatureTriggerCharacters.Should().Equal('(');
        code.SignatureRetriggerCharacters.Should().Equal(',');
    }

    [Fact]
    public async Task WhatTheObjectDoesNotAnswer_IsNeverAsked()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save"));
        var (code, line) = await app.OpenAsync();
        SpinWait.SpinUntil(() => code.TriggerCharacters.Count > 0, TimeSpan.FromMinutes(1));
        var (document, caret) = At("a.S|");

        (await code.HoverAsync(document, caret, default)).Should().BeNull();
        (await code.FoldsAsync(document, default)).Should().BeEmpty();

        line.Sent.Should().ContainSingle("only opening was asked");
    }

    [Fact]
    public async Task AnEdit_SendsTheLinesThatDiffer()
    {
        var provider = new NamesProvider("Save");
        await using var app = await CodeServerApp.ServingAsync(_ => provider);
        var (code, line) = await app.OpenAsync();
        var file = CodeDocument.FromLines([.. Enumerable.Range(0, 1600).Select(n => $"    var line{n} = Compute({n}, \"some text of the line\");")]);
        var caret = new CodePosition(800, 4);

        await code.CompleteAsync(file, caret, Typing, default);
        var typed = file.Replace(new CodeRange(caret), "S", out var after);
        await code.CompleteAsync(typed, after, Typing, default);
        await code.CompleteAsync(typed, after, Typing, default);
        var split = typed.Replace(new CodeRange(after), "\n\n", out var below);
        await code.CompleteAsync(split, below, Typing, default);
        var joined = split.Replace(new CodeRange(after, below), "", out var back);
        await code.CompleteAsync(joined, back, Typing, default);

        provider.Asked.Select(asked => asked.Text).Should().Equal(file.Text, typed.Text, typed.Text, split.Text, joined.Text);
        line.Sent[1].Bytes.Should().BeGreaterThan(80_000, "the server had nothing of it");
        line.Sent.Skip(2).Select(sent => sent.Bytes).Should().OnlyContain(bytes => bytes < 1024);
        line.Sent[3].Question.Text!.Change.Should().BeNull("the server has that text");
    }

    [Fact]
    public async Task TwoQuestionsAboutOneKey_AreAnsweredWhicheverComesFirst()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        var (code, line) = await app.OpenAsync();
        var (document, caret) = At("Cou|nt");

        for (var i = 0; i < 20; i++)
        {
            document = document.Replace(new CodeRange(caret), "x", out caret);
            var answers = await Task.WhenAll(code.HoverAsync(document, caret, default), code.HoverAsync(document, caret, default));
            answers.Select(hover => hover!.Text).Should().OnlyContain(text => text == document.Text);
        }
        line.Sent.Should().HaveCount(41, "none was lost");
    }

    [Fact]
    public async Task AServerStartedAgain_IsToldTheTextOnce()
    {
        await using var before = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        await using var after = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        var (code, line) = await before.OpenAsync();
        var (document, caret) = At("one\ntwo|\nthree");
        await code.HoverAsync(document, caret, default);

        line.Client = after.Client;
        var typed = document.Replace(new CodeRange(caret), "!", out caret);
        var asked = line.Sent.Count;
        (await code.HoverAsync(typed, caret, default))!.Text.Should().Be("two!");

        line.Sent.Skip(asked).Select(sent => (sent.Question.Text!.Since, sent.Question.Text.Change!.Lines.Count)).Should()
            .Equal([(1, 1), (0, 3)], "the edit first, then the whole text");
    }

    [Fact]
    public async Task TwoInstancesInTurn_EachAnswerTheTextAsItStands()
    {
        await using var one = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        await using var other = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        var (code, line) = await one.OpenAsync();
        var (document, caret) = At("one\ntwo|\nthree");

        for (var i = 0; i < 24; i++)
        {
            line.Client = (i % 2 == 0 ? other : one).Client;
            document = document.Replace(new CodeRange(caret), "x", out caret);
            (await code.HoverAsync(document, caret, default))!.Text.Should().Be("two" + new string('x', i + 1));
        }

        line.Sent.Skip(5).Where(sent => sent.Question.Text!.Since == 0).Should()
            .BeEmpty("each instance is told from the text it has, once it has one");
    }

    [Fact]
    public async Task ATextEachInstanceLostInTurn_IsToldWhole()
    {
        await using var one = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        await using var other = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        var (code, line) = await one.OpenAsync();
        var (document, caret) = At("one\ntwo|\nthree");
        foreach (var instance in new[] { one, other, one, one })
        {
            line.Client = instance.Client;
            document = document.Replace(new CodeRange(caret), "x", out caret);
            await code.HoverAsync(document, caret, default);
        }

        // Told from the fourth, which only one has, then from the second, which only the other has.
        line.Turns.Enqueue(other.Client);
        line.Turns.Enqueue(one.Client);
        line.Turns.Enqueue(other.Client);
        var asked = line.Sent.Count;
        document = document.Replace(new CodeRange(caret), "x", out caret);

        (await code.HoverAsync(document, caret, default))!.Text.Should().Be("twoxxxxx");
        line.Sent.Skip(asked).Select(sent => sent.Question.Text!.Since).Should().Equal(4, 2, 0);
    }

    [Fact]
    public async Task TheNextKey_CancelsTheQuestionOnTheServer()
    {
        var asked = new TaskCompletionSource();
        var cancelled = new TaskCompletionSource();
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save")
        {
            Waits = async cancellation =>
            {
                asked.SetResult();
                await using var _ = cancellation.Register(cancelled.SetResult);
                await cancelled.Task;
                cancellation.ThrowIfCancellationRequested();
            },
        }, null, ("QuestionTimeout", "01:00:00"));
        var (code, _) = await app.OpenAsync();
        var (document, caret) = At("a.S|");
        using var key = new CancellationTokenSource();

        var answer = code.CompleteAsync(document, caret, Typing, key.Token);
        await asked.Task.WaitAsync(TimeSpan.FromMinutes(1));
        key.Cancel();

        await cancelled.Task.WaitAsync(TimeSpan.FromMinutes(1));
        await FluentActions.Awaiting(() => answer).Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task KeysThatLeftTheirQuestions_AreToldFromTheTextTheServerAnswered()
    {
        Task? left = null;
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save")
        {
            Waits = cancellation => (left ?? Task.CompletedTask).WaitAsync(cancellation),
        });
        var (code, line) = await app.OpenAsync();
        var (document, caret) = At("a.|\nb\nc");
        await code.CompleteAsync(document, caret, Typing, default);
        var asked = line.Sent.Count;

        left = new TaskCompletionSource().Task;
        for (var i = 0; i < 2 * ServedCode.Kept; i++)
        {
            using var key = new CancellationTokenSource();
            document = document.Replace(new CodeRange(caret), "S", out caret);
            var answer = code.CompleteAsync(document, caret, Typing, key.Token);
            key.Cancel();
            await FluentActions.Awaiting(() => answer).Should().ThrowAsync<OperationCanceledException>();
        }
        left = null;
        await code.CompleteAsync(document.Replace(new CodeRange(caret), "S", out caret), caret, Typing, default);

        line.Sent.Skip(asked).Select(sent => (sent.Question.Text!.Since, sent.Question.Text.Change!.Lines.Count)).Should()
            .Equal(Enumerable.Repeat((1, 1), 2 * ServedCode.Kept + 1), "none is told whole, however many went unanswered");
    }

    [Fact]
    public async Task AListPastTheMost_IsCutToTheOnesTheEditorShowsFirst()
    {
        // In no order, one the provider means the editor to open on among the worst of them, and one the word does not match.
        var names = Enumerable.Range(0, 60).Select(n => $"{(char)('a' + n % 26)}Set{n:00}").Append("Get").ToArray();
        CodeCompletionItem Written(CodeCompletionItem item) => item.Label == "zSet51" ? item with { Preselect = true } : item;
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider(names) { Written = Written }, null, ("MaxItems", "10"));
        var (code, line) = await app.OpenAsync();
        var editor = new CodeEditorController("x.Set") { Selection = new CodeRange(new CodePosition(0, 5)) };
        editor.Completion.Providers.Add(new NamesProvider(names) { Written = Written });
        editor.Completion.Invoke();
        SpinWait.SpinUntil(() => editor.Completion.IsOpen, TimeSpan.FromMinutes(1)).Should().BeTrue();

        var list = await ListAsync(code, "x.Set|");

        list.IsIncomplete.Should().BeTrue("the next letter asks again");
        list.Items.Select(item => item.Label).Should().BeEquivalentTo(
            editor.Completion.Items.Take(10).Select(match => match.Item.Label).Append("zSet51"));
        list.Items.Select(item => item.Label).Should().Equal(names.Where(name => list.Items.Any(item => item.Label == name)),
            "they are in their provider's order, which is what tells two equal ones apart");
        (await code.ResolveAsync(list.Items[^1], default)).Documentation.Should().Be($"What {list.Items[^1].Label} does.");
    }

    [Fact]
    public async Task ANameNobodyServes_IsSaidOnce_AndAskedNoMore()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save"));
        var (code, line) = await app.OpenAsync("other");

        await FluentActions.Awaiting(() => ListAsync(code, "a.S|")).Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*no code named 'other'*UseCodeServer*");
        var asked = line.Sent.Count;
        (await ListAsync(code, "a.Sa|")).Items.Should().BeEmpty();
        (await ListAsync(code, "a.Sav|")).Items.Should().BeEmpty();

        line.Sent.Should().HaveCount(asked);
    }

    [Fact]
    public async Task QuestionsOnTheirWayWhenTheFirstIsRefused_SayNothing()
    {
        var line = new HeldCodeLine();
        var code = new ServedCode("other", "", line);
        var questions = Enumerable.Range(0, 4).Select(_ => ListAsync(code, "a.S|")).ToArray();
        line.Asked.Should().Be(5, "the editor asks what is served before anything is typed");

        for (var i = 1; i <= questions.Length; i++) line.Answer(i, CodeReplyKind.Refused);
        await Task.WhenAll(questions).ContinueWith(_ => { }, TaskScheduler.Default).WaitAsync(TimeSpan.FromMinutes(1));

        questions.Count(question => question.IsFaulted).Should().Be(1);
        questions.Where(question => !question.IsFaulted).Should().OnlyContain(question => question.Result.Items.Count == 0);
    }

    [Fact]
    public async Task ALongerTextsAnswerThatComesLater_LeavesTheShortestTooLong()
    {
        var line = new HeldCodeLine();
        var code = new ServedCode("pad", "", line);
        var longer = ListAsync(code, "0123456789Save|");
        var shorter = ListAsync(code, "0123456789S|");

        line.Answer(2, CodeReplyKind.TooLong);
        await FluentActions.Awaiting(() => shorter).Should().ThrowAsync<InvalidOperationException>();
        line.Answer(1, CodeReplyKind.TooLong);
        await FluentActions.Awaiting(() => longer).Should().ThrowAsync<InvalidOperationException>();
        var between = ListAsync(code, "0123456789Sa|");

        line.Asked.Should().Be(3, "a shorter one was refused");
        (await between).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task ATextTooLong_IsAskedAboutAgainOnceItIsShorter()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save"), null, ("MaxDocumentLength", "10"));
        var (code, line) = await app.OpenAsync();

        await FluentActions.Awaiting(() => ListAsync(code, "0123456789S|")).Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*MaxDocumentLength*");
        var asked = line.Sent.Count;
        (await ListAsync(code, "0123456789Sa|")).Items.Should().BeEmpty();
        line.Sent.Should().HaveCount(asked, "a longer one would be refused too");

        (await ListAsync(code, "a.S|")).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task AFailure_IsTheQuestionsOwn_AndTheNextOneIsAsked()
    {
        var fails = true;
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save")
        {
            Waits = _ => fails ? throw new InvalidOperationException("The provider's own words.") : Task.CompletedTask,
        });
        var (code, _) = await app.OpenAsync();

        (await FluentActions.Awaiting(() => ListAsync(code, "a.S|")).Should().ThrowAsync<HttpRequestException>())
            .Which.Message.Should().NotContain("own words", "what failed on the server is the server's log's");
        fails = false;

        (await ListAsync(code, "a.Sa|")).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task AnEditorWhoseServerWasAway_LearnsWhatItServesWithItsFirstQuestion()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save"));
        using var nobody = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:1") };
        var line = new HttpCodeLine(nobody);
        var code = new ServedCode("pad", "", line);
        await line.AnsweredAsync(1);
        line.Client = app.Client;

        (await ListAsync(code, "a.S|")).Items.Should().ContainSingle();

        code.TriggerCharacters.Should().Equal('.');
    }
}
