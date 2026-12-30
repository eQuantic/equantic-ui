using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What can be done at the caret of the code editor's engine, with no screen (#1122): who is asked and when, the order
/// the answers are listed in, the keys of the list and what choosing an action writes. The bulb's and the list's drawing
/// have tests of their own.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeActionsTests : IDisposable
{
    private const string Text = "var total = 1;\n    total = totl + 2;\nreturn;";

    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeActionsTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private sealed class Provider(Func<CodeActionRequest, Task<IReadOnlyList<CodeAction>>> answer) : ICodeActionProvider
    {
        public Provider(params CodeAction[] actions) : this(_ => Task.FromResult<IReadOnlyList<CodeAction>>(actions))
        {
        }

        public List<CodeActionRequest> Asked { get; } = [];

        public List<CancellationToken> Tokens { get; } = [];

        public Func<CodeAction, Task<CodeAction>> Resolves { get; init; } = action => Task.FromResult(action);

        public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation)
        {
            Asked.Add(request);
            Tokens.Add(cancellation);
            return answer(request);
        }

        public Task<CodeAction> ResolveActionAsync(CodeAction action, CancellationToken cancellation) => Resolves(action);
    }

    private static CodeRange On(int line, int from, int to) => new(new CodePosition(line, from), new CodePosition(line, to));

    private static CodeAction Fix(string title, params CodeTextEdit[] edits) =>
        new(title) { Kind = CodeActionKind.QuickFix, Edits = [new CodeDocumentEdit(edits)] };

    private static CodeAction Spelling => Fix("Change to 'total'", new CodeTextEdit(On(1, 12, 16), "total"));

    private static CodeEditorController Editor(params ICodeActionProvider[] providers) => Editor(out _, providers);

    private static CodeEditorController Editor(out TestKeyboard keyboard, params ICodeActionProvider[] providers)
    {
        var editor = new CodeEditorController(Text, CodeLanguages.CSharp);
        editor.Actions.Delay = TimeSpan.Zero;
        foreach (var provider in providers) editor.Actions.Providers.Add(provider);
        editor.Actions.Enabled = true;
        keyboard = TestKeyboard.On(editor.FocusNode);
        return editor;
    }

    private static void Caret(CodeEditorController editor, int line, int column) =>
        editor.Selection = new CodeRange(new CodePosition(line, column));

    private static bool Press(CodeEditorController editor, string key, KeyModifiers modifiers = KeyModifiers.None) =>
        editor.HandleKey(key, modifiers, KeyboardConvention.Standard, null);

    private static bool Ask(CodeEditorController editor) => Press(editor, ".", KeyModifiers.Command);

    private static IEnumerable<string> Titles(CodeEditorController editor) => editor.Actions.Items.Select(action => action.Title);

    // ---- when they are asked --------------------------------------------------------------------------------

    [Fact]
    public void WhereTheCaretRests_TheProvidersAreAskedWithTheProblemsThere()
    {
        var provider = new Provider(Spelling);
        var editor = Editor(provider);
        var wrong = new CodeDiagnostic(On(1, 12, 16), "The name 'totl' does not exist.");
        var elsewhere = new CodeDiagnostic(On(2, 0, 6), "Not all paths return a value.");
        editor.Diagnostics.Report([wrong, elsewhere]);
        provider.Asked.Clear();

        Caret(editor, 1, 14);

        var asked = provider.Asked.Should().ContainSingle().Subject;
        asked.Problems.Should().Equal(wrong);
        asked.Range.Should().Be(new CodeRange(new CodePosition(1, 14)));
        asked.Trigger.Should().Be(CodeActionTrigger.Automatic);
        editor.Actions.IsOffering.Should().BeTrue();
        editor.Actions.IsOpen.Should().BeFalse("nobody asked for the list");
    }

    [Fact]
    public async Task ThreeCharactersTypedAtOnce_AreOneQuestion_AboutTheTextWithTheThree()
    {
        var ui = new HeldUiThread();
        UiDispatcher.Current = ui;
        var provider = new Provider(Spelling);
        var editor = Editor();
        editor.Actions.Delay = TimeSpan.FromMilliseconds(40);
        editor.Actions.Providers.Add(provider);
        editor.Insert("a");
        editor.Insert("b");
        editor.Insert("c");
        provider.Asked.Should().BeEmpty();
        await ui.RunUntil(() => provider.Asked.Count > 0);
        await ui.RunFor(editor.Actions.Delay);
        provider.Asked.Should().ContainSingle().Which.Document.Line(0).Should().StartWith("abc");
    }

    [Fact]
    public void AHostThatDrawsNothing_AReadOnlyEditor_AndOneWithoutTheKeyboard_AskNobody()
    {
        var provider = new Provider(Spelling);
        var side = Editor(provider);
        side.Actions.Enabled = false;
        provider.Asked.Clear();
        Caret(side, 1, 14);
        Ask(side).Should().BeFalse();
        side.CanExecute(CodeCommand.ShowActions).Should().BeFalse();

        var read = Editor(provider);
        read.ReadOnly = true;
        provider.Asked.Clear();
        Caret(read, 1, 14);
        Ask(read).Should().BeFalse();

        var left = Editor(out var keyboard, provider);
        keyboard.Leaves();
        provider.Asked.Clear();
        Caret(left, 1, 14);
        provider.Asked.Should().BeEmpty();

        Ask(Editor()).Should().BeFalse("there is nobody to ask");
    }

    [Fact]
    public void AnAnswerToAnotherText_OrAnotherPlace_IsDropped()
    {
        var late = new List<TaskCompletionSource<IReadOnlyList<CodeAction>>>();
        var provider = new Provider(_ =>
        {
            late.Add(new TaskCompletionSource<IReadOnlyList<CodeAction>>());
            return late[^1].Task;
        });
        var editor = Editor(provider);
        late.Clear();
        provider.Tokens.Clear();
        Caret(editor, 1, 14);
        Caret(editor, 1, 15);
        provider.Tokens[0].IsCancellationRequested.Should().BeTrue();
        late[0].SetResult([Spelling]);
        editor.Actions.Items.Should().BeEmpty();

        editor.Insert("x");
        late[1].SetResult([Spelling]);
        editor.Actions.Items.Should().BeEmpty();
    }

    // ---- what is kept ---------------------------------------------------------------------------------------

    [Fact]
    public void AlongTheLine_WhatIsOfferedStaysUntilTheNewAnswer_AndOnAnotherLineItLeaves()
    {
        var answers = new Queue<TaskCompletionSource<IReadOnlyList<CodeAction>>>();
        var provider = new Provider(_ =>
        {
            var answer = new TaskCompletionSource<IReadOnlyList<CodeAction>>();
            answers.Enqueue(answer);
            return answer.Task;
        });
        var editor = Editor(provider);
        answers.Clear();
        Caret(editor, 1, 14);
        answers.Dequeue().SetResult([Spelling]);
        editor.Actions.IsOffering.Should().BeTrue();

        Caret(editor, 1, 2);
        editor.Actions.IsOffering.Should().BeTrue();
        answers.Dequeue().SetResult([]);
        editor.Actions.IsOffering.Should().BeFalse();

        Caret(editor, 1, 14);
        answers.Dequeue().SetResult([Spelling]);
        Caret(editor, 2, 0);
        editor.Actions.IsOffering.Should().BeFalse();
    }

    [Fact]
    public void AnEdit_AndTheKeyboardLeaving_TakeWhatIsOfferedDown()
    {
        var once = true;
        var provider = new Provider(_ => Task.FromResult<IReadOnlyList<CodeAction>>(once ? [Spelling] : []));
        var editor = Editor(out var keyboard, provider);
        Caret(editor, 1, 14);
        once = false;
        editor.Insert("x");
        editor.Actions.IsOffering.Should().BeFalse();

        once = true;
        Caret(editor, 1, 2);
        editor.Actions.IsOffering.Should().BeTrue();
        keyboard.Leaves();
        editor.Actions.IsOffering.Should().BeFalse();
    }

    [Fact]
    public void OnlyWhatCannotRun_LightsNoBulb()
    {
        var editor = Editor(new Provider(new CodeAction("Extract method") { DisabledReason = "Select the code to extract." }));
        Caret(editor, 1, 14);
        editor.Actions.Items.Should().ContainSingle();
        editor.Actions.IsOffering.Should().BeFalse();
    }

    // ---- the order ------------------------------------------------------------------------------------------

    [Fact]
    public void TheFixesComeFirst_ThenThePreferred_ThenByKind_ThenAsAnswered()
    {
        var editor = Editor(
            new Provider(
                new CodeAction("Sort usings") { Kind = CodeActionKind.Source },
                new CodeAction("Extract method") { Kind = CodeActionKind.Extract },
                new CodeAction("Use a ternary") { Kind = CodeActionKind.Rewrite, IsPreferred = true }),
            new Provider(
                Fix("Generate 'totl'"),
                Fix("Change to 'total'") with { IsPreferred = true },
                new CodeAction("Extract local") { Kind = CodeActionKind.Extract }));
        Ask(editor).Should().BeTrue();
        Titles(editor).Should().Equal("Change to 'total'", "Generate 'totl'", "Use a ternary", "Extract method",
            "Extract local", "Sort usings");
    }

    [Fact]
    public void OneThatFails_OffersNothing_AndTheOthersAreListed()
    {
        var failed = new List<string>();
        var editor = Editor(new Provider(_ => throw new InvalidOperationException("down")), new Provider(Spelling));
        editor.Actions.Failed += error => failed.Add(error.Message);
        Ask(editor);
        Titles(editor).Should().Equal("Change to 'total'");
        failed.Should().Equal("down");
    }

    // ---- the list -------------------------------------------------------------------------------------------

    [Fact]
    public void TheKeyListsThem_TheArrowsMove_AndEnterWritesOne_AsOneUndoStep()
    {
        var provider = new Provider(Fix("Generate 'totl'"), Spelling);
        var editor = Editor(provider);
        Caret(editor, 1, 14);
        provider.Asked.Clear();
        Ask(editor).Should().BeTrue();
        provider.Asked.Should().ContainSingle().Which.Trigger.Should().Be(CodeActionTrigger.Invoked);
        editor.Actions.IsOpen.Should().BeTrue();
        editor.Actions.Selected.Should().Be(0);
        editor.ClaimsEscape(KeyboardConvention.Standard).Should().BeTrue();

        Press(editor, "ArrowDown").Should().BeTrue();
        Press(editor, "ArrowDown").Should().BeTrue("the last one holds it");
        editor.Actions.Selected.Should().Be(1);
        Press(editor, "Enter").Should().BeTrue();

        editor.Actions.IsOpen.Should().BeFalse();
        editor.Document.Line(1).Should().Be("    total = total + 2;");
        editor.Undo();
        editor.Document.Text.Should().Be(Text);
    }

    [Fact]
    public void OneAlone_IsListedToo()
    {
        var editor = Editor(new Provider(Spelling));
        Ask(editor);
        editor.Actions.IsOpen.Should().BeTrue();
        editor.Document.Text.Should().Be(Text);
    }

    [Fact]
    public void TheArrowsPassOverWhatCannotRun_AndNothingRunsIt()
    {
        var ran = new List<string>();
        CodeAction Of(string title, string? reason = null) => new(title) { DisabledReason = reason, Run = () => ran.Add(title) };
        var editor = Editor(new Provider(Of("a", "no"), Of("b"), Of("c", "no"), Of("d")));
        Ask(editor);
        editor.Actions.Selected.Should().Be(1);
        Press(editor, "ArrowDown");
        editor.Actions.Selected.Should().Be(3);
        Press(editor, "ArrowUp");
        Press(editor, "ArrowUp");
        editor.Actions.Selected.Should().Be(1);
        editor.Actions.Select(2).Should().BeFalse();
        editor.Actions.Selected.Should().Be(1);
        editor.Actions.Select(3).Should().BeTrue();
        editor.Actions.Accept().Should().BeTrue();
        ran.Should().Equal("d");
    }

    [Fact]
    public void EnterInAListWithNothingToRun_BreaksNoLine()
    {
        var editor = Editor(new Provider(new CodeAction("Extract method") { DisabledReason = "Select the code to extract." }));
        Ask(editor);
        Press(editor, "Enter").Should().BeTrue();
        editor.Document.Text.Should().Be(Text);
    }

    [Fact]
    public void EscapeClosesTheList_AndLeavesTheBulb()
    {
        var editor = Editor(new Provider(Spelling));
        Caret(editor, 1, 14);
        Ask(editor);
        Press(editor, "Escape").Should().BeTrue();
        editor.Actions.IsOpen.Should().BeFalse();
        editor.Actions.IsOffering.Should().BeTrue();
        editor.Actions.Open().Should().BeTrue("a press on the bulb lists what it stands for");
        editor.Actions.IsOpen.Should().BeTrue();
    }

    [Fact]
    public void AKeyOfTheCodes_ClosesTheList_AndDoesWhatItDoes()
    {
        var editor = Editor(new Provider(Spelling));
        Caret(editor, 1, 14);
        Ask(editor);
        Press(editor, "Shift", KeyModifiers.Shift);
        editor.Actions.IsOpen.Should().BeTrue("a modifier alone is no key yet");
        Press(editor, "ArrowLeft").Should().BeTrue();
        editor.Actions.IsOpen.Should().BeFalse();
        editor.Caret.Should().Be(new CodePosition(1, 13));

        Ask(editor);
        editor.Insert("x");
        editor.Actions.IsOpen.Should().BeFalse();
        editor.Document.Line(1).Should().Contain("txotl");
    }

    [Fact]
    public void WhereNothingIsOffered_ItIsSaid_UntilTheNextKey()
    {
        var editor = Editor(new Provider());
        Caret(editor, 1, 14);
        editor.Actions.NothingAt.Should().BeNull("nobody asked");
        Ask(editor).Should().BeTrue();
        editor.Actions.IsOpen.Should().BeFalse();
        editor.Actions.NothingAt.Should().Be(new CodePosition(1, 14));
        editor.ClaimsEscape(KeyboardConvention.Standard).Should().BeTrue();
        Press(editor, "Escape").Should().BeTrue();
        editor.Actions.NothingAt.Should().BeNull();
    }

    /// <summary>What the editor asks by itself must not take the place of what the person asked for: the list they are
    /// waiting for would never open.</summary>
    [Fact]
    public void ProblemsThatArriveWhileThePersonWaits_DoNotReplaceTheirQuestion()
    {
        var late = new List<TaskCompletionSource<IReadOnlyList<CodeAction>>>();
        var editor = Editor(new Provider(_ =>
        {
            late.Add(new TaskCompletionSource<IReadOnlyList<CodeAction>>());
            return late[^1].Task;
        }));
        late.Clear();
        Ask(editor);
        editor.Diagnostics.Report([new CodeDiagnostic(On(1, 12, 16), "The name 'totl' does not exist.")]);
        late.Should().ContainSingle();
        late[0].SetResult([Spelling]);
        editor.Actions.IsOpen.Should().BeTrue();
    }

    /// <summary>A provider whose answers wait to be given, one for each question.</summary>
    private static (Provider Provider, List<TaskCompletionSource<IReadOnlyList<CodeAction>>> Late) Slow()
    {
        var late = new List<TaskCompletionSource<IReadOnlyList<CodeAction>>>();
        return (new Provider(_ =>
        {
            late.Add(new TaskCompletionSource<IReadOnlyList<CodeAction>>());
            return late[^1].Task;
        }), late);
    }

    [Fact]
    public void WhatWasAskedBeforeAPressOnTheBulb_DoesNotCloseTheListItOpens()
    {
        var (provider, late) = Slow();
        var editor = Editor(provider);
        Caret(editor, 1, 14);
        late[^1].SetResult([Spelling]);
        Caret(editor, 1, 15);
        var asked = late.Count;
        editor.Actions.Open().Should().BeTrue();
        late[asked - 1].SetResult([Fix("Another")]);
        editor.Actions.IsOpen.Should().BeTrue();
        Titles(editor).Should().Equal("Change to 'total'");
    }

    /// <summary>What the list kept from being asked, and what was out as it opened, is asked once it closes: the bulb would
    /// go on listing what was offered before the caret moved, or before the problems there changed.</summary>
    [Fact]
    public void AfterTheListCloses_TheBulbIsForWhereTheCaretIs()
    {
        var (provider, late) = Slow();
        var editor = Editor(provider);
        Caret(editor, 1, 14);
        late[^1].SetResult([Spelling]);
        Caret(editor, 1, 15);
        editor.Actions.Open().Should().BeTrue();
        editor.Diagnostics.Report([new CodeDiagnostic(On(1, 12, 16), "The name 'totl' does not exist.")]);
        var asked = late.Count;
        Press(editor, "Escape").Should().BeTrue();
        late.Should().HaveCount(asked + 1);
        provider.Asked[^1].Range.Start.Should().Be(new CodePosition(1, 15));
        provider.Asked[^1].Problems.Should().ContainSingle();
        late[^1].SetResult([Fix("Another")]);
        editor.Actions.IsOpen.Should().BeFalse();
        editor.Actions.Open().Should().BeTrue();
        Titles(editor).Should().Equal("Another");
    }

    /// <summary>A completion that waits to be asked for, and answers at once.</summary>
    private sealed class Words : ICodeCompletionProvider
    {
        public IReadOnlyList<char> TriggerCharacters => [];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation) => Task.FromResult(new CodeCompletionList([new CodeCompletionItem("total")]));
    }

    [Fact]
    public void AListAskedFor_IsNotShownOverWhatThePersonWentOnTo()
    {
        var (provider, late) = Slow();
        var editor = Editor(provider);
        editor.Completion.Providers.Add(new Words());
        Caret(editor, 1, 14);
        Ask(editor);
        var asked = late.Count;
        Press(editor, " ", KeyModifiers.Command).Should().BeTrue();
        editor.Completion.IsOpen.Should().BeTrue();
        provider.Tokens[asked - 1].IsCancellationRequested.Should().BeTrue();
        foreach (var one in late) one.TrySetResult([Spelling]);
        editor.Actions.IsOpen.Should().BeFalse();
        editor.Completion.IsOpen.Should().BeTrue();
        editor.Actions.IsOffering.Should().BeTrue("the editor asked again by itself, for the bulb");
    }

    /// <summary>An app opens the completion from a button of its own, with no key and no press in the code: the list of
    /// actions would keep the arrows and Enter under it.</summary>
    [Fact]
    public void ACompletionTheAppOpens_ClosesTheList_AndDropsOneAskedFor()
    {
        var ran = 0;
        var editor = Editor(new Provider(new CodeAction("Run") { Run = () => ran++ }));
        editor.Completion.Providers.Add(new Words());
        Caret(editor, 1, 14);
        Ask(editor);
        editor.Actions.IsOpen.Should().BeTrue();
        editor.Completion.Invoke().Should().BeTrue();
        editor.Completion.IsOpen.Should().BeTrue();
        editor.Actions.IsOpen.Should().BeFalse();
        editor.Actions.IsOffering.Should().BeTrue("the bulb stays, as it does when the list is closed");
        Press(editor, "Enter").Should().BeTrue();
        ran.Should().Be(0);
        editor.Document.Text.Should().NotBe(Text, "Enter took the word that is listed");

        var (provider, late) = Slow();
        var waiting = Editor(provider);
        waiting.Completion.Providers.Add(new Words());
        Caret(waiting, 1, 14);
        Ask(waiting);
        waiting.Completion.Invoke();
        foreach (var one in late) one.TrySetResult([Spelling]);
        waiting.Actions.IsOpen.Should().BeFalse();
        waiting.Completion.IsOpen.Should().BeTrue();
    }

    [Fact]
    public void AListAskedFor_IsDroppedByEscape_AndByAPressWhereTheCaretIs()
    {
        foreach (var leave in new Action<CodeEditorController>[]
                 {
                     editor => Press(editor, "Escape"),
                     editor => editor.HandlePointer(PointerPhase.Down, new Point(editor.CaretRect(editor.Caret).X, editor.CaretRect(editor.Caret).Y + 1), KeyModifiers.None, 1),
                 })
        {
            var (provider, late) = Slow();
            var editor = Editor(provider);
            Caret(editor, 1, 14);
            Ask(editor);
            Press(editor, "Shift", KeyModifiers.Shift);
            var asked = late.Count;
            leave(editor);
            late.Count.Should().Be(asked + 1);
            foreach (var one in late) one.TrySetResult([Spelling]);
            editor.Actions.IsOpen.Should().BeFalse();
        }
    }

    [Fact]
    public void OtherProviders_AreAsked_AndWhatTheOnesBeforeOfferedIsDropped()
    {
        var editor = Editor(new Provider(Spelling));
        Caret(editor, 1, 14);
        editor.Actions.Providers.Clear();
        editor.Actions.Check();
        editor.Actions.IsOffering.Should().BeFalse();

        editor.Actions.Providers.Add(new Provider(Fix("Another")));
        editor.Actions.Check();
        Titles(editor).Should().Equal("Another");
    }

    // ---- what one does --------------------------------------------------------------------------------------

    [Fact]
    public void ItsEditsAreWritten_ThenThoseOfOtherDocumentsGoToTheApp_ThenItRuns()
    {
        var told = new List<string>();
        var editor = Editor(new Provider(new CodeAction("Move to Payment.cs")
        {
            Edits =
            [
                new CodeDocumentEdit([new CodeTextEdit(On(0, 0, 14), "")]),
                new CodeDocumentEdit([new CodeTextEdit(On(0, 0, 0), "var total = 1;")]) { Document = "Payment.cs" },
            ],
            Run = () => told.Add("ran"),
        }));
        editor.EditRequested += edits => told.Add($"{edits.Single().Document} after '{editor.Document.Line(0)}'");
        Ask(editor);
        Press(editor, "Enter");
        told.Should().Equal("Payment.cs after ''", "ran");
    }

    /// <summary>The selection goes where it would with the edits written one after another, the last first
    /// (<see cref="CodeEdit.Carry"/>): over seeded edits that add and take lines, touch each other and stand around, inside
    /// and at the ends of what is selected.</summary>
    [Fact]
    public void TheSelectionGoes_WhereOneEditAfterAnotherTakesIt()
    {
        const string text = "abc\n\nde f\ng\nhij klm\n\nno";
        for (var seed = 0; seed < 3_000; seed++)
        {
            var random = new Random(seed);
            var document = CodeDocument.FromText(text);
            CodePosition At(int offset)
            {
                var before = text[..offset];
                return new CodePosition(before.Count(c => c == '\n'), offset - (before.LastIndexOf('\n') + 1));
            }
            var edits = new List<CodeTextEdit>();
            var from = random.Next(4);
            while (from <= text.Length && edits.Count < 6)
            {
                var to = Math.Min(text.Length, from + random.Next(5));
                edits.Add(new CodeTextEdit(new CodeRange(At(from), At(to)), new[] { "", "x", "yz\n", "\n", "\nw\nv" }[random.Next(5)]));
                from = Math.Max(from + 1, to) + (random.Next(2) == 0 ? 0 : random.Next(6));
            }
            var picked = new CodeRange(At(random.Next(text.Length + 1)), At(random.Next(text.Length + 1)));
            if (random.Next(2) == 0) picked = new CodeRange(picked.Start);

            var expected = picked;
            var expectedText = document;
            foreach (var edit in edits.AsEnumerable().Reverse())
            {
                var carried = new CodeEdit(edit.Range, "", edit.Text, expected, expected, false).Carry(expected);
                expected = expected.IsEmpty ? new CodeRange(carried.End) : carried;
                expectedText = expectedText.Replace(edit.Range, edit.Text, out _);
            }

            var editor = new CodeEditorController(text, CodeLanguages.PlainText);
            editor.Actions.Providers.Add(new Provider(Fix("Rewrite", [.. edits])));
            editor.Actions.Enabled = true;
            editor.Selection = picked;
            var asked = editor.Selection;
            Ask(editor).Should().BeTrue();
            Press(editor, "Enter").Should().BeTrue();
            editor.Document.Text.Should().Be(expectedText.Text, $"seed {seed}");
            var written = expectedText.Text != text;
            editor.Selection.Should().Be(written ? expected : asked, $"seed {seed}, {picked} through {string.Join(", ", edits)}");
        }
    }

    [Fact]
    public void OneWithNothingToWriteYet_IsCompletedByItsOwnProvider()
    {
        var other = new Provider(Fix("Other", new CodeTextEdit(On(0, 0, 3), "int"))) { Resolves = _ => throw new InvalidOperationException("not mine") };
        var provider = new Provider(new CodeAction("Change to 'total'") { Kind = CodeActionKind.QuickFix, IsPreferred = true, Data = 7 })
        {
            Resolves = action => Task.FromResult(action with { Edits = Spelling.Edits }),
        };
        var editor = Editor(other, provider);
        Ask(editor);
        Press(editor, "Enter");
        editor.Document.Line(1).Should().Be("    total = total + 2;");
        editor.Document.Line(0).Should().StartWith("var");
    }

    [Fact]
    public void ACompletionThatComesAfterAnEdit_IsDropped()
    {
        var late = new TaskCompletionSource<CodeAction>();
        var ran = 0;
        var editor = Editor(new Provider(new CodeAction("Slow")) { Resolves = _ => late.Task });
        Ask(editor);
        Press(editor, "Enter");
        editor.Insert("x");
        late.SetResult(Spelling with { Run = () => ran++ });
        editor.Document.Text.Should().Be("x" + Text);
        ran.Should().Be(0);
    }

    [Fact]
    public void EditsThatOverlap_WriteNothing_AndRunNothing()
    {
        var told = new List<string>();
        var editor = Editor(new Provider(new CodeAction("Broken")
        {
            Edits =
            [
                new CodeDocumentEdit([new CodeTextEdit(On(0, 0, 5), "a"), new CodeTextEdit(On(0, 3, 8), "b")]),
                new CodeDocumentEdit([new CodeTextEdit(On(0, 0, 0), "c")]) { Document = "Other.cs" },
            ],
            Run = () => told.Add("ran"),
        }));
        editor.EditRequested += _ => told.Add("asked");
        editor.Actions.Failed += error => told.Add(error.GetType().Name);
        Ask(editor);
        Press(editor, "Enter");
        editor.Document.Text.Should().Be(Text);
        told.Should().Equal(nameof(InvalidOperationException));
    }

    /// <summary>What an action does in the app, in another document, or not at all leaves the line as it was, with as much
    /// to offer: the bulb that went as the action was chosen is there again, the caret where it was.</summary>
    [Fact]
    public void AnActionThatWritesNothingHere_LeavesTheBulbWhereItWas()
    {
        var elsewhere = new CodeDocumentEdit([new CodeTextEdit(On(0, 0, 0), "c")]) { Document = "Other.cs" };
        var overlapping = new CodeDocumentEdit([new CodeTextEdit(On(0, 0, 5), "a"), new CodeTextEdit(On(0, 3, 8), "b")]);
        foreach (var action in new[]
                 {
                     new CodeAction("Runs") { Run = () => { } },
                     new CodeAction("Writes elsewhere") { Edits = [elsewhere] },
                     new CodeAction("Is refused") { Edits = [overlapping] },
                     new CodeAction("Is completed with nothing"),
                 })
        {
            var provider = new Provider(action);
            var editor = Editor(provider);
            Caret(editor, 1, 14);
            Ask(editor);
            var asked = provider.Asked.Count;
            Press(editor, "Enter").Should().BeTrue();
            editor.Document.Text.Should().Be(Text);
            provider.Asked.Should().HaveCount(asked + 1, action.Title);
            provider.Asked[^1].Trigger.Should().Be(CodeActionTrigger.Automatic);
            editor.Actions.IsOffering.Should().BeTrue(action.Title);
            editor.Actions.IsOpen.Should().BeFalse();
        }
    }

    /// <summary>An edit asks by itself, so an action that writes here is followed by what the edit alone is.</summary>
    [Fact]
    public void AnActionThatWritesHere_IsFollowedByNoQuestionOfItsOwn()
    {
        CodeEditorController editor = null!;
        var provider = new Provider(new CodeAction("Writes by itself") { Run = () => editor.Insert("x") });
        editor = Editor(provider);
        var asked = provider.Asked.Count;
        editor.Insert("y");
        var byAnEdit = provider.Asked.Count - asked;
        Ask(editor);
        asked = provider.Asked.Count;
        Press(editor, "Enter");
        editor.Document.Line(0).Should().StartWith("yx");
        provider.Asked.Should().HaveCount(asked + byAnEdit);
    }

    [Fact]
    public void WhatAnActionRuns_Throwing_IsReported()
    {
        var failed = new List<string>();
        var editor = Editor(new Provider(new CodeAction("Run") { Run = () => throw new InvalidOperationException("no server") }));
        editor.Actions.Failed += error => failed.Add(error.Message);
        Ask(editor);
        Press(editor, "Enter").Should().BeTrue();
        failed.Should().Equal("no server");
    }
}
