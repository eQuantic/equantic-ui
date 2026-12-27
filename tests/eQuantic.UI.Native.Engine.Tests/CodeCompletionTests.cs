using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The completion of an editor (<see cref="CodeCompletion"/>), driven as a person drives it: keys and
/// typed text through the editor's own doors, and providers that answer at once, late, wrongly or
/// not at all. No host and no screen, which is the plan's point (§5): what the list does is decided
/// here, once, and a realizer only draws it.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeCompletionTests : IDisposable
{
    // An answer is applied through the process's UI dispatcher when it comes back on another thread;
    // these tests answer on their own, so whatever a hosted app left armed is put aside.
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeCompletionTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    // ---- the fixtures ---------------------------------------------------------------------------

    /// <summary>A provider that answers at once with its items, and says what it was asked.</summary>
    private sealed class Provider : ICodeCompletionProvider
    {
        public List<CodeCompletionItem> Items { get; } = [];
        public bool Incomplete { get; init; }
        public IReadOnlyList<char> TriggerCharacters { get; init; } = [];
        public Exception? Throws { get; init; }
        public Exception? Faults { get; init; }
        /// <summary>Registers, on every request, a callback that throws when the request is
        /// cancelled: a language server's adapter whose connection dropped.</summary>
        public bool ThrowsOnCancel { get; init; }
        public Func<CodeCompletionItem, CodeCompletionItem>? Resolver { get; init; }
        public List<(CodePosition Position, CodeCompletionContext Context)> Asked { get; } = [];
        public List<string> Resolved { get; } = [];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation)
        {
            Asked.Add((position, context));
            if (ThrowsOnCancel) cancellation.Register(() => throw new InvalidOperationException("the connection dropped"));
            if (Throws is not null) throw Throws;
            if (Faults is not null) return Task.FromException<CodeCompletionList>(Faults);
            return Task.FromResult(new CodeCompletionList(Items.ToList(), Incomplete));
        }

        public Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation)
        {
            Resolved.Add(item.Label);
            return Task.FromResult(Resolver?.Invoke(item) ?? item);
        }
    }

    /// <summary>A provider whose answers come when the test says so, in whatever order it says.</summary>
    private sealed class LateProvider : ICodeCompletionProvider
    {
        private readonly List<TaskCompletionSource<CodeCompletionList>> _pending = [];
        public List<CancellationToken> Cancellations { get; } = [];
        public IReadOnlyList<char> TriggerCharacters { get; init; } = [];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation)
        {
            Cancellations.Add(cancellation);
            var answer = new TaskCompletionSource<CodeCompletionList>();
            _pending.Add(answer);
            return answer.Task;
        }

        public int Count => _pending.Count;

        public void Answer(int request, params string[] labels) =>
            _pending[request].SetResult(new CodeCompletionList(labels.Select(label => new CodeCompletionItem(label)).ToList()));

        public void AnswerItems(int request, params CodeCompletionItem[] items) =>
            _pending[request].SetResult(new CodeCompletionList(items));

        /// <summary>Answers with <paramref name="labels"/>, asking to be asked again as the word changes.</summary>
        public void AnswerIncomplete(int request, params string[] labels) =>
            _pending[request].SetResult(new CodeCompletionList(
                labels.Select(label => new CodeCompletionItem(label)).ToList(), true));
    }

    /// <summary>A language server's shape: a COMPLETE answer of its own words that begin with the word asked,
    /// and what it was asked for, with which trigger.</summary>
    private sealed class PrefixProvider(params string[] words) : ICodeCompletionProvider
    {
        public List<(string Word, CodeCompletionTrigger Trigger)> Asked { get; } = [];

        /// <summary>The length from which its answer is complete: a shorter word gets an incomplete one, as a
        /// server that answers only the first page of a short prefix does.</summary>
        public int CompleteFrom { get; init; }

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation)
        {
            var line = document.Line(position.Line);
            var start = position.Column;
            while (start > 0 && CodeDocument.IsWordChar(line[start - 1])) start--;
            var word = line[start..position.Column];
            Asked.Add((word, context.Trigger));
            return Task.FromResult(new CodeCompletionList(words
                .Where(candidate => candidate.StartsWith(word, StringComparison.Ordinal))
                .Select(candidate => new CodeCompletionItem(candidate)).ToList(), word.Length < CompleteFrom));
        }
    }

    /// <summary>A UI thread that is never the caller's: everything is posted, and runs when drained.</summary>
    private sealed class QueueDispatcher : IUiDispatcher
    {
        private readonly Queue<Action> _queue = new();
        public bool IsOnUiThread => false;
        public void Post(Action work) => _queue.Enqueue(work);

        public void Drain()
        {
            while (_queue.TryDequeue(out var work)) work();
        }
    }

    private static Provider Offering(params string[] labels)
    {
        var provider = new Provider();
        provider.Items.AddRange(labels.Select(label => new CodeCompletionItem(label)));
        return provider;
    }

    /// <summary>An editor over <paramref name="text"/>, its caret at the end, asking the providers.</summary>
    private static CodeEditorController Editor(string text, params ICodeCompletionProvider[] providers) =>
        Editor(text, CodeLanguages.CSharp, providers);

    private static CodeEditorController Editor(string text, ICodeLanguage language,
        params ICodeCompletionProvider[] providers)
    {
        var editor = new CodeEditorController(text, language);
        foreach (var provider in providers) editor.Completion.Providers.Add(provider);
        editor.Selection = new CodeRange(editor.Document.End);
        return editor;
    }

    /// <summary>Types one character at a time, as a keyboard does.</summary>
    private static void Type(CodeEditorController editor, string text)
    {
        foreach (var c in text) editor.HandleText(c.ToString());
    }

    private static bool Key(CodeEditorController editor, string key, KeyModifiers modifiers = KeyModifiers.None) =>
        editor.HandleKey(key, modifiers, KeyboardConvention.Standard, null);

    private static List<string> Labels(CodeEditorController editor) =>
        editor.Completion.Items.Select(match => match.Item.Label).ToList();

    private static string SelectedLabel(CodeEditorController editor) =>
        editor.Completion.Items[editor.Completion.Selected].Item.Label;

    // ---- asking once, filtering locally -----------------------------------------------------------

    [Fact]
    public void AnEditor_OffersNothingUntilItIsGivenAProvider()
    {
        var editor = new CodeEditorController("", CodeLanguages.CSharp);

        editor.Completion.Providers.Should().BeEmpty(
            "a list nothing draws must never take a key, so whoever draws it says what it offers");
        Type(editor, "ret");
        Key(editor, " ", KeyModifiers.Command).Should().BeFalse();
        editor.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void StartingAWord_AsksOnce_AndTypingFiltersWhatWasAnswered()
    {
        var provider = Offering("Column", "ColorToken", "Row", "Collection");
        var editor = Editor("", provider);

        Type(editor, "Col");

        provider.Asked.Should().ContainSingle();
        provider.Asked[0].Context.Trigger.Should().Be(CodeCompletionTrigger.Typing);
        provider.Asked[0].Context.Character.Should().Be('C');
        provider.Asked[0].Context.Language.Should().BeSameAs(CodeLanguages.CSharp);
        provider.Asked[0].Position.Should().Be(new CodePosition(0, 1));
        editor.Completion.IsOpen.Should().BeTrue();
        editor.Completion.Start.Should().Be(new CodePosition(0, 0));
        // Three prefixes of equal worth, then by their text: the order is the rule's, not the answer's.
        Labels(editor).Should().Equal("Collection", "ColorToken", "Column");
        editor.Completion.Items[0].Highlights.Should().Equal(0, 1, 2);

        Type(editor, "u");

        Labels(editor).Should().Equal("Column");
        provider.Asked.Should().ContainSingle("a complete answer is filtered as the word grows, never asked for again");
    }

    [Fact]
    public void ABetterMatch_RanksFirst_WhateverOrderTheProviderAnswered()
    {
        var editor = Editor("", Offering("CopyLine", "Column"));

        Type(editor, "col");

        Labels(editor).Should().Equal("Column", "CopyLine");
    }

    [Fact]
    public void AWordTypedBeforeTheAnswerCame_FiltersIt_WhenItComes()
    {
        var late = new LateProvider();
        var editor = Editor("", late);

        Type(editor, "Colu");
        editor.Completion.IsLoading.Should().BeTrue();
        editor.Completion.IsOpen.Should().BeFalse();
        late.Count.Should().Be(1, "the word was started once");

        late.Answer(0, "Collection", "Column");

        editor.Completion.IsLoading.Should().BeFalse();
        Labels(editor).Should().Equal("Column");
    }

    // ---- the list's keys ---------------------------------------------------------------------------

    [Fact]
    public void Enter_AcceptsTheSelectedEntry_OverTheWordTyped_AndOneUndoGivesTheWordBack()
    {
        var editor = Editor("var x = ", Offering("Column", "Row"));
        Type(editor, "Co");

        Key(editor, "Enter").Should().BeTrue();

        editor.Document.Text.Should().Be("var x = Column");
        editor.Caret.Should().Be(new CodePosition(0, 14));
        editor.Completion.IsOpen.Should().BeFalse();
        editor.Undo();
        editor.Document.Text.Should().Be("var x = Co", "accepting is one step of its own");
    }

    [Fact]
    public void Enter_EndsTheLine_WhenTheWordIsTypedOutInFull()
    {
        var editor = Editor("", Offering("int", "interface"));
        Type(editor, "int");
        editor.Completion.IsOpen.Should().BeTrue();
        SelectedLabel(editor).Should().Be("int");

        Key(editor, "Enter").Should().BeTrue();

        editor.Document.Text.Should().Be("int\n", "taking the word that is already there changes nothing");
        editor.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void Tab_Accepts_EvenAWordTypedOutInFull()
    {
        var editor = Editor("", Offering("int", "interface"));
        Type(editor, "int");

        Key(editor, "Tab").Should().BeTrue();

        editor.Document.Text.Should().Be("int", "Tab took the list's entry, and indented nothing");
        editor.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void Escape_ClosesTheList_AndOnlyTheList()
    {
        var editor = Editor("", Offering("Column"));
        Type(editor, "Co");

        Key(editor, "Escape").Should().BeTrue("closing the list is what that Escape meant");

        editor.Completion.IsOpen.Should().BeFalse();
        editor.TabMovesFocus.Should().BeFalse("the trap on Tab is released by the NEXT Escape");
        Key(editor, "Escape").Should().BeFalse();
        editor.TabMovesFocus.Should().BeTrue();
    }

    [Fact]
    public void AListAskedForAfterEscape_ArmsTheTrapOnTabAgain()
    {
        var editor = Editor("", Offering("Column"));
        Key(editor, "Escape").Should().BeFalse();
        editor.TabMovesFocus.Should().BeTrue("Escape with no list releases the trap");

        // ⌃Space is a key like any other, and the Escape after it closes the list it asked for, only it.
        Key(editor, " ", KeyModifiers.Control).Should().BeTrue();
        editor.Completion.IsOpen.Should().BeTrue();
        Key(editor, "Escape").Should().BeTrue();

        editor.TabMovesFocus.Should().BeFalse("a key was pressed since the Escape that released it");
        Key(editor, "Tab").Should().BeTrue("Tab indents, and stays in the editor");
        editor.Document.Text.Should().Be("    ");
    }

    [Fact]
    public void TheArrowsWalkTheList_RoundFromTheLastToTheFirst()
    {
        var editor = Editor("", Offering("Cab", "Cad", "Cat"));
        Type(editor, "Ca");
        editor.Completion.Selected.Should().Be(0);

        Key(editor, "ArrowDown").Should().BeTrue();
        editor.Completion.Selected.Should().Be(1);
        Key(editor, "ArrowDown");
        Key(editor, "ArrowDown");
        editor.Completion.Selected.Should().Be(0);
        Key(editor, "ArrowUp");
        editor.Completion.Selected.Should().Be(2);
        editor.Caret.Should().Be(new CodePosition(0, 2), "the arrows walked the list, not the text");

        Key(editor, "Enter");
        editor.Document.Text.Should().Be("Cat");
    }

    [Fact]
    public void WithOneEntryShowing_TheArrowsMoveTheCaret()
    {
        var editor = Editor("first\n", Offering("Column"));
        Type(editor, "Co");

        Key(editor, "ArrowUp").Should().BeTrue();

        editor.Caret.Line.Should().Be(0);
        editor.Completion.IsOpen.Should().BeFalse("the caret left the word");
    }

    [Fact]
    public void ThePageKeys_StepAPage_AndStopAtEitherEnd()
    {
        var editor = Editor("", Offering(Enumerable.Range(0, 30).Select(i => $"Item{i:00}").ToArray()));
        editor.Completion.PageSize = 10;
        Type(editor, "It");

        Key(editor, "PageDown");
        editor.Completion.Selected.Should().Be(10);
        Key(editor, "PageDown");
        Key(editor, "PageDown");
        editor.Completion.Selected.Should().Be(29);
        Key(editor, "PageUp");
        editor.Completion.Selected.Should().Be(19);
    }

    [Fact]
    public void ControlSpace_AsksForTheList_WhereNoWordIsTyped()
    {
        var provider = Offering("beta", "alpha");
        var editor = Editor("x = ", provider);

        // A browser reports ⌃ as the command key, and a Mac's shell as Control: both ask.
        Key(editor, " ", KeyModifiers.Control).Should().BeTrue();

        provider.Asked.Should().ContainSingle().Which.Context.Trigger.Should().Be(CodeCompletionTrigger.Invoked);
        editor.Completion.Start.Should().Be(new CodePosition(0, 4));
        Labels(editor).Should().Equal("alpha", "beta");

        Key(editor, "Escape");
        Key(editor, " ", KeyModifiers.Command).Should().BeTrue();
        editor.Completion.IsOpen.Should().BeTrue();
    }

    // ---- what opens a list, and what closes one ---------------------------------------------------

    [Fact]
    public void ATriggerCharacter_AsksOnlyItsProvider_FromAfterIt()
    {
        var members = new Provider { TriggerCharacters = ['.'] };
        members.Items.Add(new CodeCompletionItem("Theme", CodeCompletionKind.Property));
        members.Items.Add(new CodeCompletionItem("Route", CodeCompletionKind.Property));
        var words = Offering("context");
        var editor = Editor("", members, words);
        Type(editor, "context");
        var askedBefore = words.Asked.Count;

        Type(editor, ".");

        members.Asked[^1].Context.Trigger.Should().Be(CodeCompletionTrigger.Character);
        members.Asked[^1].Context.Character.Should().Be('.');
        members.Asked[^1].Position.Should().Be(new CodePosition(0, 8));
        words.Asked.Should().HaveCount(askedBefore, "a trigger character is a claim of the provider that declared it");
        editor.Completion.Start.Should().Be(new CodePosition(0, 8));
        Labels(editor).Should().Equal("Route", "Theme");

        Type(editor, "Th");
        Key(editor, "Enter");
        editor.Document.Text.Should().Be("context.Theme");
    }

    [Fact]
    public void NoListOpensUnasked_InACommentOrAString_AndControlSpaceStillOpensOne()
    {
        var provider = Offering("Column");
        var editor = Editor("", provider);

        Type(editor, "// Co");
        editor.Completion.IsOpen.Should().BeFalse();
        Type(editor, "\n\"Co");
        editor.Completion.IsOpen.Should().BeFalse();
        provider.Asked.Should().BeEmpty();

        Key(editor, " ", KeyModifiers.Command).Should().BeTrue();
        editor.Completion.IsOpen.Should().BeTrue();
    }

    [Fact]
    public void ANumber_OpensNoList()
    {
        var provider = Offering("x1");
        var editor = Editor("", provider);

        Type(editor, "12");

        provider.Asked.Should().BeEmpty();
    }

    [Fact]
    public void AReadOnlyEditor_NeverOpensAList()
    {
        var provider = Offering("Column");
        var editor = Editor("Co", provider);
        editor.ReadOnly = true;

        Key(editor, " ", KeyModifiers.Command).Should().BeFalse();

        provider.Asked.Should().BeEmpty();
    }

    /// <summary>
    /// Turning an editor read-only closes the list it shows and drops an answer still on its way: the
    /// list stayed open, and a late answer opened one, in an editor that completes nothing (found by
    /// Copilot reviewing #653).
    /// </summary>
    [Fact]
    public void TurningReadOnly_ClosesTheList_AndDropsAnAnswerStillOnItsWay()
    {
        var editor = Editor("", Offering("Column"));
        Type(editor, "Co");
        editor.Completion.IsOpen.Should().BeTrue();

        editor.ReadOnly = true;

        editor.Completion.IsOpen.Should().BeFalse("a read-only editor completes nothing");

        var late = new LateProvider();
        var waiting = Editor("", late);
        Type(waiting, "Co");
        waiting.ReadOnly = true;
        late.Cancellations[0].IsCancellationRequested.Should().BeTrue("the answer is no longer wanted");
        late.Answer(0, "Column");

        waiting.Completion.IsOpen.Should().BeFalse("an answer for an editor that reads only now opens nothing");
    }

    [Fact]
    public void LeavingTheWord_ClosesTheList()
    {
        var editor = Editor("x ", Offering("Column"));
        Type(editor, "Co");
        Key(editor, "ArrowLeft");
        editor.Completion.IsOpen.Should().BeTrue("the caret is still in the word, and the word is now C");
        Labels(editor).Should().Equal("Column");

        Key(editor, "ArrowLeft");
        editor.Completion.IsOpen.Should().BeFalse("the caret is before the word now");

        Type(editor, "C");
        Key(editor, "ArrowRight", KeyModifiers.Shift);
        editor.Completion.IsOpen.Should().BeFalse("a selection is not a word being typed");
    }

    [Fact]
    public void ACharacterThatEndsAWord_ClosesTheList()
    {
        var editor = Editor("", Offering("Column"));
        Type(editor, "Co");

        Type(editor, " ");

        editor.Completion.IsOpen.Should().BeFalse();
        editor.Document.Text.Should().Be("Co ");
    }

    [Fact]
    public void LosingTheKeyboard_ClosesTheList()
    {
        var editor = Editor("", Offering("Column"));
        var keyboard = TestKeyboard.On(editor.FocusNode);
        Type(editor, "Co");

        keyboard.Leaves();

        editor.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void ReplacingTheDocument_ClosesTheList()
    {
        var editor = Editor("", Offering("Column"));
        Type(editor, "Co");

        editor.Document = CodeDocument.FromText("another file");

        editor.Completion.IsOpen.Should().BeFalse();
    }

    // ---- latency: answers that arrive late, and answers nobody wants ------------------------------

    [Fact]
    public void AnAnswerForAListAlreadyClosed_IsDropped_AndItsRequestCancelled()
    {
        var late = new LateProvider();
        var editor = Editor("", late);
        Type(editor, "Co");

        Key(editor, "Escape").Should().BeFalse("nothing was showing, so Escape goes on to mean what it means");
        late.Cancellations[0].IsCancellationRequested.Should().BeTrue();
        late.Answer(0, "Column");

        editor.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void ANewerRequest_DropsTheOlderAnswer_HoweverLateItComes()
    {
        var late = new LateProvider { TriggerCharacters = ['.'] };
        var editor = Editor("", late);
        Type(editor, "a");
        Type(editor, ".");
        late.Count.Should().Be(2);

        late.Answer(1, "Theme");
        late.Answer(0, "apple");

        Labels(editor).Should().Equal("Theme");
        late.Cancellations[0].IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public void EnterWithNothingShowing_EndsTheLine_AndDropsTheRequest()
    {
        var late = new LateProvider();
        var editor = Editor("", late);
        Type(editor, "Co");

        Key(editor, "Enter").Should().BeTrue();
        late.Answer(0, "Column");

        editor.Document.Text.Should().Be("Co\n");
        editor.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void AnIncompleteAnswer_IsAskedForAgainAsTheWordChanges_AndACompleteOneIsNot()
    {
        var server = new Provider { Incomplete = true };
        server.Items.Add(new CodeCompletionItem("Column"));
        var local = Offering("Colossus");
        var editor = Editor("", server, local);

        Type(editor, "Co");

        server.Asked.Should().HaveCount(2);
        server.Asked[1].Context.Trigger.Should().Be(CodeCompletionTrigger.Incomplete);
        server.Asked[1].Position.Should().Be(new CodePosition(0, 2));
        local.Asked.Should().ContainSingle();
        Labels(editor).Should().Equal("Colossus", "Column");
    }

    /// <summary>
    /// A complete answer covers the words that extend the word it was asked for, and no other (#1016): ⌃Space at
    /// the end of <c>Col</c>, then Backspace, and the provider is asked again for <c>Co</c>, as the list opened,
    /// so the entry it offers for the shorter word shows. A letter typed after that extends the word it was
    /// asked for last, and asks nothing.
    /// </summary>
    [Fact]
    public void ACompleteAnswer_IsAskedForAgain_OnceTheCaretGoesBackPastItsWord()
    {
        var server = new PrefixProvider("Column", "Colossus", "Count");
        var editor = Editor("Col", server);

        editor.Completion.Invoke().Should().BeTrue();
        Labels(editor).Should().BeEquivalentTo("Column", "Colossus");

        Key(editor, "Backspace");

        server.Asked.Should().Equal(("Col", CodeCompletionTrigger.Invoked), ("Co", CodeCompletionTrigger.Invoked));
        Labels(editor).Should().Contain("Count", "the entry the provider offers for the word as it stands");

        Type(editor, "u");
        server.Asked.Should().HaveCount(2, "Cou extends Co, the word its answer was asked for");
        Labels(editor)[0].Should().Be("Count", "the best match for Cou, the others matching it loosely");
    }

    /// <summary>A list a word typed opened is asked again as a typing list, and a provider whose complete
    /// answer the word still extends is not asked at all (#1016): the server, incomplete until three letters,
    /// was last asked for <c>Col</c>, and the local words for <c>C</c>.</summary>
    [Fact]
    public void GoingBack_AsksOnlyTheProvidersWhoseWordWasLeft_AsTheListOpened()
    {
        var server = new PrefixProvider("Column", "Count") { CompleteFrom = 3 };
        var local = Offering("Colossus", "Count");
        var editor = Editor("", server, local);

        Type(editor, "Col");
        server.Asked[^1].Should().Be(("Col", CodeCompletionTrigger.Incomplete));
        var asked = server.Asked.Count;
        Key(editor, "Backspace");

        server.Asked.Should().HaveCount(asked + 1);
        server.Asked[^1].Should().Be(("Co", CodeCompletionTrigger.Typing));
        local.Asked.Should().ContainSingle("its answer was asked for C, which Co still extends");
        Labels(editor).Should().Contain("Count");
    }

    [Fact]
    public void AnAnswerOffTheUiThread_IsPostedToIt()
    {
        var dispatcher = new QueueDispatcher();
        UiDispatcher.Current = dispatcher;
        var editor = Editor("", Offering("Column"));

        Type(editor, "Co");
        editor.Completion.IsOpen.Should().BeFalse("the answer waits for the thread the list is read on");

        dispatcher.Drain();
        editor.Completion.IsOpen.Should().BeTrue();
        Labels(editor).Should().Equal("Column");
    }

    // ---- answers one by one (#620) ----------------------------------------------------------------

    /// <summary>
    /// A provider that never answers, a language server that hangs, holds back no other: each answer shows
    /// as it arrives. The list waited for every provider, so the language's words and the document's were
    /// held back for every word typed after it.
    /// </summary>
    [Fact]
    public void AProviderThatNeverAnswers_HoldsBackNoOther()
    {
        var never = new LateProvider();
        var editor = Editor("", never, Offering("Column", "Count"));

        Type(editor, "Co");

        Labels(editor).Should().Equal("Column", "Count");
        editor.Completion.IsLoading.Should().BeTrue("a provider asked has not answered");
    }

    /// <summary>
    /// A later answer is listed in the order of the providers, whatever the order the answers landed in, and
    /// the entry selected stays selected: the first provider's copy of an entry both offer is the one listed,
    /// as it would be had they answered together.
    /// </summary>
    [Fact]
    public void ALaterAnswer_IsListedInTheProvidersOrder_AndTheSelectedEntryStaysSelected()
    {
        var first = new LateProvider();
        var second = new Provider();
        second.Items.Add(new CodeCompletionItem("Column") { Detail = "the second's" });
        var editor = Editor("", first, second);
        Type(editor, "Co");
        SelectedLabel(editor).Should().Be("Column");

        first.AnswerItems(0, new CodeCompletionItem("Color"), new CodeCompletionItem("Column") { Detail = "the first's" },
            new CodeCompletionItem("Count"));

        Labels(editor).Should().Equal("Color", "Column", "Count");
        SelectedLabel(editor).Should().Be("Column", "the entry selected stays selected when an answer lands");
        editor.Completion.Items[editor.Completion.Selected].Item.Detail.Should().Be("the first's",
            "the first provider's copy is listed, whichever answered first");
        editor.Completion.IsLoading.Should().BeFalse();
    }

    /// <summary>
    /// Asking a provider again, because it called its answer incomplete, cancels its own request and no
    /// other: the answer a slow provider still owes lands. Every request was one, and asking one provider
    /// again dropped the others' answers for good.
    /// </summary>
    [Fact]
    public void AnIncompleteAnswerAskedAgain_LeavesASlowProvidersRequestOut()
    {
        var slow = new LateProvider();
        var incomplete = new Provider { Incomplete = true };
        incomplete.Items.Add(new CodeCompletionItem("Column"));
        var editor = Editor("", slow, incomplete);

        Type(editor, "Co");

        incomplete.Asked.Should().HaveCount(2, "the word changed, and its answer was incomplete");
        slow.Count.Should().Be(1, "the slow provider was asked once");
        slow.Cancellations[0].IsCancellationRequested.Should().BeFalse("its request is still wanted");
        slow.Answer(0, "Count");
        Labels(editor).Should().Equal("Column", "Count");
    }

    /// <summary>
    /// Each incomplete answer is asked for again once the word is not the one IT answered for: a slow
    /// provider's answer, for a word left behind while a quicker one was asked again, is asked again too.
    /// One word was kept for the whole list, the one asked last, and the slow answer matched it.
    /// </summary>
    [Fact]
    public void ASlowIncompleteAnswer_ForAWordLeftBehind_IsAskedForAgain()
    {
        var slow = new LateProvider();
        var quick = new Provider { Incomplete = true };
        quick.Items.Add(new CodeCompletionItem("Column"));
        var editor = Editor("", quick, slow);
        editor.HandleText("C");
        editor.HandleText("o");
        quick.Asked.Should().HaveCount(2, "the quick answer was incomplete and the word changed");

        slow.AnswerIncomplete(0, "Count");

        slow.Count.Should().Be(2, "its answer was for \"C\", and the word is \"Co\"");
        slow.AnswerIncomplete(1, "Count");
        slow.Count.Should().Be(2, "its answer is now for the word typed");
        Labels(editor).Should().Equal("Column", "Count");
    }

    /// <summary>
    /// A letter typed and then backspaced replaces the request still out for the word with the letter:
    /// the answer in hand is for the word typed, but that request's answer would land over it, with what
    /// the provider offers for a word nobody is typing any more. The word the provider was asked for last
    /// decides, not the word of the answer it holds.
    /// </summary>
    [Fact]
    public void ALetterTypedThenBackspaced_ReplacesTheRequestOutForTheWordWithIt()
    {
        var server = new LateProvider();
        var editor = Editor("", server);
        editor.HandleText("C");
        server.AnswerIncomplete(0, "Cat", "Column");
        editor.HandleText("o");
        server.Count.Should().Be(2, "the answer was incomplete, and the word changed");

        Key(editor, "Backspace").Should().BeTrue();

        server.Count.Should().Be(3, "asked again for \"C\", which its request still out was not for");
        server.Cancellations[1].IsCancellationRequested.Should().BeTrue("the request for \"Co\" is replaced");
        server.Answer(1, "Column");
        Labels(editor).Should().Equal("Cat", "Column");
        server.AnswerIncomplete(2, "Cat", "Column");
        Labels(editor).Should().Equal("Cat", "Column");
        server.Count.Should().Be(3);
    }

    /// <summary>
    /// A list asked for is heard of once its requests are out, so <see cref="CodeCompletion.IsLoading"/>
    /// already says so: it was heard of before the requests were made, and a list whose providers all
    /// answer late never said it was loading, whoever drew a spinner from <c>Changed</c>.
    /// </summary>
    [Fact]
    public void AListAskedFor_IsHeardOfAsLoading_UntilItsProviderAnswers()
    {
        var server = new LateProvider();
        var editor = Editor("", server);
        var heard = new List<bool>();
        editor.Completion.Changed += () => heard.Add(editor.Completion.IsLoading);

        editor.Completion.Invoke().Should().BeTrue();
        heard.Should().Equal([true], "⌃Space asked a provider that has not answered");
        server.Answer(0, "Column");
        heard.Should().Equal([true, false]);

        editor.Completion.Dismiss();
        heard.Clear();
        editor.HandleText("C");
        heard.Should().Equal([true], "a word started asked it again");
    }

    /// <summary>
    /// An answer that withdraws every entry the list showed takes them away at once, though another
    /// provider is still out: the list waited for that provider without taking the answer, and went on
    /// showing what had been withdrawn.
    /// </summary>
    [Fact]
    public void AnAnswerWithdrawingEveryEntry_TakesThemAway_WhileAnotherProviderIsOut()
    {
        var withdrawing = new LateProvider();
        var slow = new LateProvider();
        var editor = Editor("", withdrawing, slow);
        editor.HandleText("C");
        withdrawing.AnswerIncomplete(0, "Column");
        Labels(editor).Should().Equal("Column");
        editor.HandleText("o");
        withdrawing.Count.Should().Be(2, "its answer was incomplete");

        withdrawing.Answer(1);

        editor.Completion.IsOpen.Should().BeFalse("no provider offers anything for \"Co\" now");
        editor.Completion.IsLoading.Should().BeTrue("the slow provider may still offer something");
        slow.Answer(0, "Count");
        Labels(editor).Should().Equal("Count");
    }

    [Fact]
    public void TheListClosesForWantOfOffers_OnlyOnceEveryProviderHasAnswered()
    {
        var late = new LateProvider();
        var editor = Editor("", late, Offering());
        Type(editor, "Co");
        editor.Completion.IsLoading.Should().BeTrue("the late provider may still offer something");

        late.AnswerItems(0);

        editor.Completion.IsLoading.Should().BeFalse();
        editor.Completion.Dismiss().Should().BeFalse("nothing was offered, and the list closed");
    }

    // ---- what providers can say ---------------------------------------------------------------------

    [Fact]
    public void AProviderThatThrows_IsReported_AndTheOthersStillShow()
    {
        var editor = Editor("",
            new Provider { Throws = new InvalidOperationException("at once") },
            new Provider { Faults = new InvalidOperationException("later") },
            Offering("Column"));
        var failures = new List<Exception>();
        editor.Completion.Failed += failures.Add;

        Type(editor, "Co");

        failures.Select(failure => failure.Message).Should().Equal("at once", "later");
        Labels(editor).Should().Equal("Column");
    }

    [Fact]
    public void ACancellationAProviderThrowsOnItsOwn_IsItsFailure()
    {
        // Nothing cancelled the request: the provider gave up by itself, and that is a failure.
        var editor = Editor("", new Provider { Faults = new OperationCanceledException("gave up") }, Offering("Column"));
        var failures = new List<Exception>();
        editor.Completion.Failed += failures.Add;

        Type(editor, "Co");

        failures.Select(failure => failure.Message).Should().Equal("gave up");
        Labels(editor).Should().Equal("Column");
    }

    [Fact]
    public void ACancellationAProviderThrowsOnItsOwn_WhileResolving_IsItsFailure()
    {
        var provider = new Provider { Resolver = _ => throw new OperationCanceledException("gave up resolving") };
        provider.Items.Add(new CodeCompletionItem("Column"));
        var editor = Editor("", provider);
        var failures = new List<Exception>();
        editor.Completion.Failed += failures.Add;

        Type(editor, "Co");

        editor.Completion.IsOpen.Should().BeTrue("the list it was resolving for is still open");
        failures.Select(failure => failure.Message).Should().Equal("gave up resolving");
    }

    [Fact]
    public void ACancellationThatThrows_IsReported_AndTheKeyThatClosedTheListStillTypes()
    {
        var provider = new Provider { ThrowsOnCancel = true };
        provider.Items.Add(new CodeCompletionItem("Column"));
        var editor = Editor("", provider);
        var failures = new List<Exception>();
        editor.Completion.Failed += failures.Add;
        Type(editor, "Co");

        // The space ends the word, the list closes, and closing cancels the request.
        Type(editor, " ");

        editor.Document.Text.Should().Be("Co ");
        editor.Completion.IsOpen.Should().BeFalse();
        failures.Should().ContainSingle().Which.Should().BeOfType<AggregateException>()
            .Which.InnerExceptions.Should().ContainSingle().Which.Message.Should().Be("the connection dropped");
    }

    [Fact]
    public void ACancellationThatThrows_IsReported_AndAnIncompleteAnswerIsStillAskedForAgain()
    {
        var provider = new Provider { Incomplete = true, ThrowsOnCancel = true };
        provider.Items.Add(new CodeCompletionItem("Column"));
        var editor = Editor("", provider);
        var failures = new List<Exception>();
        editor.Completion.Failed += failures.Add;
        Type(editor, "C");

        // Asking again cancels the request before it.
        Type(editor, "o");

        provider.Asked.Should().HaveCount(2, "the word changed and the answer was incomplete");
        failures.Should().ContainSingle();
        Labels(editor).Should().Equal("Column");
    }

    [Fact]
    public void ACommitCharacter_AcceptsTheSelectedEntry_AndIsTypedAfterIt()
    {
        var provider = new Provider { TriggerCharacters = ['.'] };
        provider.Items.Add(new CodeCompletionItem("Console", CodeCompletionKind.Class) { CommitCharacters = ['.', '('] });
        var editor = Editor("", provider);
        Type(editor, "Con");

        Type(editor, ".");

        editor.Document.Text.Should().Be("Console.");
        provider.Asked[^1].Context.Trigger.Should().Be(CodeCompletionTrigger.Character, "the dot then opened the members");
    }

    /// <summary>A list a dot opened, with <paramref name="typed"/> after it: the first entry is selected because it is first.</summary>
    [Theory]
    [InlineData("", "a..")] // a range
    [InlineData("Le", "a.Length.")]
    public void ACommitCharacter_WithNoWordTyped_IsTypedAlone(string typed, string text)
    {
        var editor = Members(preselected: false);
        Type(editor, typed);

        Type(editor, ".");

        editor.Document.Text.Should().Be(text);
    }

    /// <summary>A character is typed for the text, and takes an entry only where the word before it is short for that entry. A word
    /// whose characters are somewhere in it is another word, one with a capital is in the case it is meant in, and one character
    /// alone is a discard or a parameter.</summary>
    [Theory]
    [InlineData("Console", "Cons", true)]
    [InlineData("Console", "console", true)]
    [InlineData("Console", "Console", true)]
    [InlineData("BarChart", "bc", true)]
    [InlineData("BarChart", "BaCh", true)]
    [InlineData("ConsoleColor", "Color", false)] // begins a part, and not the entry
    [InlineData("DefaultHandler", "Detail", false)]
    [InlineData("DefaultHandler", "Dadl", false)]
    [InlineData("CancellationToken", "cancellationToken", false)]
    [InlineData("named", "Named", false)]
    [InlineData("uint", "u", false)]
    [InlineData("_known", "_", false)]
    [InlineData("__known", "__", false)]
    [InlineData("_known", "_k", true)]
    public void ACommitCharacter_AcceptsWhatTheWordIsShortFor(string label, string typed, bool accepted)
    {
        var provider = new Provider();
        provider.Items.Add(new CodeCompletionItem(label) { CommitCharacters = ['.'] });
        var editor = Editor("", provider);
        Type(editor, typed);
        var listed = editor.Completion.IsOpen;

        Type(editor, ".");

        editor.Document.Text.Should().Be((accepted ? label : typed) + ".");
        listed.Should().Be(CodeFuzzyMatch.Of(typed, label) is not null, "Enter and Tab still take whatever matches");
    }

    /// <summary>What is short for an entry is what is typed over the text it replaces, read against the text it is found by.</summary>
    [Fact]
    public void ACommitCharacter_ReadsAllThatTheEntryReplaces()
    {
        var provider = new Provider();
        provider.Items.Add(new CodeCompletionItem("<summary>") { CommitCharacters = ['.'], Replacing = new CodeRange(default, new CodePosition(0, 2)) });
        provider.Items.Add(new CodeCompletionItem("(byte)") { FilterText = "byte", CommitCharacters = ['.'] });
        var tag = Editor("<", provider);
        var conversion = Editor("", provider);

        Type(tag, "su.");
        Type(conversion, "by.");

        tag.Document.Text.Should().Be("<summary>.");
        conversion.Document.Text.Should().Be("(byte).");
    }

    /// <summary>What a provider expects next is accepted with no word typed, and so is what an arrow moved to.</summary>
    [Fact]
    public void ACommitCharacter_WithNoWordTyped_AcceptsWhatWasAskedFor()
    {
        var expected = Members(preselected: true);
        Type(expected, ".");
        expected.Document.Text.Should().Be("a.Rank.");

        var moved = Members(preselected: false);
        moved.Completion.Move(1);
        Type(moved, ".");
        moved.Document.Text.Should().Be("a.Rank.");

        var paged = Members(preselected: false);
        Key(paged, "PageDown");
        Type(paged, ".");
        paged.Document.Text.Should().Be("a.Rank.");

        var pointed = Members(preselected: false);
        pointed.Completion.Select(1);
        Type(pointed, ".");
        pointed.Document.Text.Should().Be("a.Rank.");

        // The word typed and taken back leaves the list's first selected again, and nobody asked for it.
        var left = Members(preselected: false);
        left.Completion.Move(1);
        Type(left, "R");
        Key(left, "Backspace");
        left.Completion.IsOpen.Should().BeTrue();
        Type(left, ".");
        left.Document.Text.Should().Be("a..");

        // And so does the list left and opened again.
        var again = Members(preselected: false);
        again.Completion.Move(1);
        Key(again, "Escape");
        Key(again, " ", KeyModifiers.Control);
        SelectedLabel(again).Should().Be("Length");
        Type(again, ".");
        again.Document.Text.Should().Be("a..");
    }

    /// <summary>An answer of another provider that lands keeps the entry moved to, and that somebody moved to it.</summary>
    [Fact]
    public void ACommitCharacter_AfterALateAnswer_AcceptsTheEntryMovedTo()
    {
        var members = new Provider { TriggerCharacters = ['.'] };
        members.Items.Add(new CodeCompletionItem("Length") { CommitCharacters = ['.'] });
        members.Items.Add(new CodeCompletionItem("Rank") { CommitCharacters = ['.'] });
        var late = new LateProvider { TriggerCharacters = ['.'] };
        var editor = Editor("a", members, late);
        Type(editor, ".");
        editor.Completion.Move(1);

        late.AnswerItems(0, new CodeCompletionItem("Clone") { CommitCharacters = ['.'] });
        Labels(editor).Should().Equal("Clone", "Length", "Rank");
        Type(editor, ".");

        editor.Document.Text.Should().Be("a.Rank.");
    }

    /// <summary>A provider asked again whose answer no longer has the entry moved to leaves the list's first, which nobody asked for.</summary>
    [Fact]
    public void ACommitCharacter_AfterAnAnswerWithoutTheEntryMovedTo_IsTypedAlone()
    {
        var late = new LateProvider { TriggerCharacters = ['.'] };
        var editor = Editor("a", late);
        Type(editor, ".");
        late.AnswerIncomplete(0, "Length", "Rank");
        Type(editor, "R");
        Key(editor, "Backspace");
        editor.Completion.Move(1);
        SelectedLabel(editor).Should().Be("Rank");

        late.AnswerItems(late.Count - 1, new CodeCompletionItem("Clone") { CommitCharacters = ['.'] });
        Labels(editor).Should().Equal("Clone");
        Type(editor, ".");

        editor.Document.Text.Should().Be("a..");
    }

    /// <summary>A space is typed for the layout as much as for the list it opens, so Enter after one breaks the line as it would
    /// with no list, and Tab, or a word, takes the entry.</summary>
    [Theory]
    [InlineData("", "Enter", "x = \n")]
    [InlineData("", "Tab", "x = Length")]
    [InlineData("L", "Enter", "x = Length")]
    public void AListASpaceOpened_LeavesEnterToTheLine_UntilAWordIsTyped(string typed, string key, string text)
    {
        var editor = Members(preselected: false, after: ' ');
        Type(editor, typed);
        editor.Completion.IsOpen.Should().BeTrue();

        Key(editor, key);

        editor.Document.Text.Should().Be(text);
        editor.Completion.IsOpen.Should().BeFalse();
    }

    /// <summary>And what was asked for is taken: what the provider expects there, and what a key moved to. A dot is typed for its
    /// list, whose first Enter takes.</summary>
    [Fact]
    public void EnterAfterASpace_TakesWhatWasAskedFor()
    {
        var expected = Members(preselected: true, after: ' ');
        Key(expected, "Enter");
        expected.Document.Text.Should().Be("x = Rank");

        var moved = Members(preselected: false, after: ' ');
        Key(moved, "ArrowDown");
        Key(moved, "Enter");
        moved.Document.Text.Should().Be("x = Rank");

        var member = Members(preselected: false);
        Key(member, "Enter");
        member.Document.Text.Should().Be("a.Length");
    }

    /// <summary>The space's question is still out when the next word begins, and its answer has nothing to say: the word is asked
    /// about then, and not from its next letter on.</summary>
    [Fact]
    public void AWordBegunBeforeAnEmptyAnswer_IsAskedAboutOnceItLands()
    {
        var late = new LateProvider { TriggerCharacters = [' '] };
        var editor = Editor("x =", late);
        Type(editor, " va");
        late.Count.Should().Be(1, "the case is a word typed before the answer");

        late.Answer(0);
        late.Count.Should().Be(2);
        late.Answer(1, "value", "volume");

        Labels(editor).Should().Equal("value");
        Key(editor, "Enter");
        editor.Document.Text.Should().Be("x = value");
    }

    /// <summary>Nothing begun, a number, and a word in a string open no list, as they open none after the answer.</summary>
    [Theory]
    [InlineData("x =", " ")]
    [InlineData("x =", " 1")]
    [InlineData("x = \"a", " v")]
    public void AnEmptyAnswer_AsksForNothingElse(string text, string typed)
    {
        var late = new LateProvider { TriggerCharacters = [' '] };
        var editor = Editor(text, late);
        Type(editor, typed);

        late.Answer(0);

        late.Count.Should().Be(1);
        editor.Completion.IsOpen.Should().BeFalse();
    }

    /// <summary>What a resolve says of an entry makes it no other: another provider's copy that lands after it is the same entry,
    /// listed once, and still the one moved to.</summary>
    [Fact]
    public void AnEntryResolved_IsTheEntryItWasAnsweredAs()
    {
        var other = new LateProvider();
        var (editor, provider) = Unwritten(other);
        Key(editor, "ArrowDown");
        provider.Resolves[1].SetResult(provider.Items[1] with { InsertText = "Total()" });

        other.AnswerItems(0, new CodeCompletionItem("Total") { SortText = "b" }, new CodeCompletionItem("Toast") { SortText = "0" });

        Labels(editor).Should().Equal("Toast", "ToString()", "Total");
        SelectedLabel(editor).Should().Be("Total");
        Key(editor, "Enter");
        editor.Document.Text.Should().Be("Total()");
    }

    /// <summary>What an entry writes may be its provider's to say once it is selected. Enter before that waits, writes it whole,
    /// in one step, and says so: the key that asked has returned.</summary>
    [Fact]
    public void AnEntryAcceptedBeforeItIsResolved_IsWrittenOnceItIs()
    {
        var (editor, provider) = Unwritten();
        var late = new List<string>();
        editor.Completion.AcceptedLate += () => late.Add(editor.Document.Text);
        editor.Completion.AcceptChangesText.Should().BeTrue();

        Key(editor, "Enter");
        Key(editor, "Enter");
        editor.Document.Text.Should().Be("To", "neither Enter ends the line nor writes the name");
        editor.Completion.IsOpen.Should().BeTrue();

        provider.Resolves[0].SetResult(provider.Items[0] with { InsertText = "ToString() => base" });

        editor.Document.Text.Should().Be("ToString() => base");
        late.Should().Equal("ToString() => base");
        editor.Completion.IsOpen.Should().BeFalse();
        editor.Undo();
        editor.Document.Text.Should().Be("To");
    }

    /// <summary>Resolved already, it is written at once, as every entry is, and nothing is said to be late.</summary>
    [Fact]
    public void AnEntryResolved_IsWrittenAtOnce()
    {
        var (editor, provider) = Unwritten();
        var late = 0;
        editor.Completion.AcceptedLate += () => late++;
        provider.Resolves[0].SetResult(provider.Items[0] with { InsertText = "ToString() => base" });
        editor.Document.Text.Should().Be("To", "nobody accepted it");

        Key(editor, "Enter");

        editor.Document.Text.Should().Be("ToString() => base");
        late.Should().Be(0);
    }

    /// <summary>Its name typed whole is not all it writes, as <c>await</c> after a call, so Enter waits and ends no line.</summary>
    [Fact]
    public void AnEntryTypedWhole_IsStillWritten()
    {
        var (editor, provider) = Unwritten();
        Type(editor, "tal");
        SelectedLabel(editor).Should().Be("Total");

        Key(editor, "Enter");
        editor.Document.Text.Should().Be("Total");
        provider.Resolves[1].SetResult(provider.Items[1] with { InsertText = "Total()" });

        editor.Document.Text.Should().Be("Total()");
    }

    /// <summary>Whatever the person does next is what they want now: an answer that lands after it writes nothing.</summary>
    [Theory]
    [InlineData("type", "Tos")]
    [InlineData("arrow", "To")]
    [InlineData("point", "To")]
    [InlineData("escape", "To")]
    public void AnEntryAcceptedAndLeft_IsNotWritten(string then, string text)
    {
        var (editor, provider) = Unwritten();
        Key(editor, "Enter");

        if (then == "type") Type(editor, "s");
        else if (then == "arrow") Key(editor, "ArrowDown");
        else if (then == "point") editor.Completion.Select(1);
        else Key(editor, "Escape");
        provider.Resolves[0].SetResult(provider.Items[0] with { InsertText = "ToString() => base" });

        editor.Document.Text.Should().Be(text);
    }

    /// <summary>An entry whose answer fails is not written as its name, and accepting it again asks again.</summary>
    [Fact]
    public void AnEntryWhoseAnswerFails_IsAskedAgain()
    {
        var (editor, provider) = Unwritten();
        var failed = 0;
        editor.Completion.Failed += _ => failed++;
        Key(editor, "Enter");
        provider.Resolves[0].SetException(new InvalidOperationException("no"));
        failed.Should().Be(1);
        editor.Document.Text.Should().Be("To");

        Key(editor, "Enter");
        provider.Resolves[1].SetResult(provider.Items[0] with { InsertText = "ToString() => base" });

        editor.Document.Text.Should().Be("ToString() => base");
    }

    /// <summary>Another provider's answer that lands meanwhile lists again, and the entry accepted is still that entry.</summary>
    [Fact]
    public void AnEntryAccepted_IsWritten_ThoughAnotherAnswerLandsFirst()
    {
        var other = new LateProvider();
        var (editor, provider) = Unwritten(other);
        Key(editor, "Enter");

        other.AnswerItems(0, new CodeCompletionItem("Toast"));
        provider.Resolves[0].SetResult(provider.Items[0] with { InsertText = "ToString() => base" });

        editor.Document.Text.Should().Be("ToString() => base");
    }

    /// <summary>What is written may take the place of more than the word, <c>override</c> before it, and the word goes on being
    /// typed: the entry matches as it did.</summary>
    [Fact]
    public void AnEntryResolvedToAWiderRange_StaysAsItsWordGrows()
    {
        var provider = new SlowlyWritten();
        var editor = Editor("override ", provider);
        editor.Selection = new CodeRange(new CodePosition(0, 9));
        Type(editor, "To");
        provider.Resolves[0].SetResult(provider.Items[0] with { InsertText = "whole", Replacing = new CodeRange(new CodePosition(0, 0), new CodePosition(0, 10)) });

        Type(editor, "S");
        Labels(editor).Should().Equal("ToString()");
        Key(editor, "Enter");

        editor.Document.Text.Should().Be("whole");
    }

    /// <summary>"To" typed, and the list on ToString, which its provider has not said what it writes, and Total.</summary>
    private static (CodeEditorController Editor, SlowlyWritten Provider) Unwritten(params ICodeCompletionProvider[] others)
    {
        var provider = new SlowlyWritten();
        var editor = Editor("", [provider, .. others]);
        Type(editor, "To");
        SelectedLabel(editor).Should().Be("ToString()");
        return (editor, provider);
    }

    private sealed class SlowlyWritten : ICodeCompletionProvider
    {
        public IReadOnlyList<CodeCompletionItem> Items { get; } =
        [
            new("ToString()") { FilterText = "ToString", SortText = "a", WrittenOnceResolved = true },
            new("Total") { SortText = "b", WrittenOnceResolved = true },
        ];

        public List<TaskCompletionSource<CodeCompletionItem>> Resolves { get; } = [];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
            CancellationToken cancellation) => Task.FromResult(new CodeCompletionList(Items));

        public Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation)
        {
            var resolve = new TaskCompletionSource<CodeCompletionItem>();
            Resolves.Add(resolve);
            return resolve.Task;
        }
    }

    /// <summary>The list <paramref name="after"/> opens, of a member and of another its provider may expect.</summary>
    private static CodeEditorController Members(bool preselected, char after = '.')
    {
        var provider = new Provider { TriggerCharacters = [after] };
        provider.Items.Add(new CodeCompletionItem("Length") { CommitCharacters = ['.'] });
        provider.Items.Add(new CodeCompletionItem("Rank") { CommitCharacters = ['.'], Preselect = preselected });
        var editor = Editor(after == ' ' ? "x =" : "a", provider);
        Type(editor, after.ToString());
        return editor;
    }

    [Fact]
    public void ACommitCharacter_AnInputMethodCommits_AcceptsOverTheWordAsItWasBeforeTheComposition()
    {
        var provider = new Provider();
        provider.Items.Add(new CodeCompletionItem("Console", CodeCompletionKind.Class) { CommitCharacters = ['.'] });
        var editor = Editor("", provider);
        Type(editor, "Con");
        // An input method composes after the word, and commits a character the entry commits on.
        editor.SetComposition("s");
        editor.Completion.IsOpen.Should().BeTrue();

        editor.HandleText(".");

        editor.Document.Text.Should().Be("Console.");
        editor.Composition.Should().BeNull();
    }

    [Fact]
    public void APreselectedEntry_IsSelected_AmongThoseThatMatchBest()
    {
        var provider = new Provider();
        provider.Items.Add(new CodeCompletionItem("Alpha"));
        provider.Items.Add(new CodeCompletionItem("ApplyLater") { Preselect = true });
        var editor = Editor("", provider);

        editor.Completion.Invoke();
        SelectedLabel(editor).Should().Be("ApplyLater", "nothing typed, every entry matches as well as any other");

        Type(editor, "Al");
        Labels(editor).Should().Equal("Alpha", "ApplyLater");
        SelectedLabel(editor).Should().Be("Alpha", "the L of ApplyLater is a part's start after a gap, and matches worse");
    }

    [Fact]
    public void AWordTypedAwayToNothing_ClosesTheList_UnlessItOpenedWithNothingTyped()
    {
        var typed = Editor("", Offering("Column"));
        Type(typed, "Co");
        Key(typed, "Backspace");
        typed.Completion.IsOpen.Should().BeTrue();
        Key(typed, "Backspace");
        typed.Completion.IsOpen.Should().BeFalse();

        var members = new Provider { TriggerCharacters = ['.'] };
        members.Items.Add(new CodeCompletionItem("Theme"));
        var dotted = Editor("context", members);
        Type(dotted, ".Th");
        Key(dotted, "Backspace");
        Key(dotted, "Backspace");
        dotted.Completion.IsOpen.Should().BeTrue("the list opened right after the dot, with nothing typed");
        Labels(dotted).Should().Equal("Theme");
    }

    [Fact]
    public void AProvidersRange_IsReplaced_ItsEndMovedByWhatWasTypedSince()
    {
        var provider = new Provider();
        // Asked with the caret in "Fo|bar", the provider replaces the whole word, past the caret.
        provider.Items.Add(new CodeCompletionItem("FooBaz")
        {
            Replacing = new CodeRange(new CodePosition(0, 0), new CodePosition(0, 5)),
        });
        var editor = Editor("Fobar", provider);
        editor.Selection = new CodeRange(new CodePosition(0, 2));
        Key(editor, " ", KeyModifiers.Command);

        Type(editor, "o");
        Key(editor, "Enter");

        editor.Document.Text.Should().Be("FooBaz");
        editor.Caret.Should().Be(new CodePosition(0, 6));
    }

    [Fact]
    public void AProvidersRange_StaysWhereItWas_WhenOnlyTheCaretMoves()
    {
        var provider = new Provider();
        // Asked with the caret in "Fo|bar", the provider replaces the whole word, past the caret.
        provider.Items.Add(new CodeCompletionItem("FooBaz")
        {
            Replacing = new CodeRange(new CodePosition(0, 0), new CodePosition(0, 5)),
        });
        var editor = Editor("Fobar()", provider);
        editor.Selection = new CodeRange(new CodePosition(0, 2));
        Key(editor, " ", KeyModifiers.Command);

        // An arrow moves the caret and edits nothing: the list follows the word, and the range is the
        // provider's as it was.
        Key(editor, "ArrowLeft");
        editor.Completion.IsOpen.Should().BeTrue();
        Key(editor, "Enter");

        editor.Document.Text.Should().Be("FooBaz()");
        editor.Caret.Should().Be(new CodePosition(0, 6));
    }

    /// <summary>
    /// What is typed at the end of a provider's range is in it, wherever the caret goes next (Copilot on
    /// #1068): carried as the end of a mark, the range left out a character typed right at its end, and
    /// after an arrow the entry went in before it, <c>Columnl</c>.
    /// </summary>
    [Fact]
    public void WhatIsTypedAtTheEndOfAProvidersRange_IsReplaced_AfterAnArrow()
    {
        var provider = new Provider();
        provider.Items.Add(new CodeCompletionItem("Column")
        {
            Replacing = new CodeRange(new CodePosition(0, 0), new CodePosition(0, 2)),
        });
        var editor = Editor("Co", provider);
        Key(editor, " ", KeyModifiers.Command);

        Type(editor, "l");
        Key(editor, "ArrowLeft");
        editor.Completion.IsOpen.Should().BeTrue();
        Key(editor, "Enter");

        editor.Document.Text.Should().Be("Column");
    }

    [Fact]
    public void TwoProvidersOfferingOneEntry_ListItOnce_AsTheFirstOneSaidIt()
    {
        var first = new Provider();
        first.Items.Add(new CodeCompletionItem("return", CodeCompletionKind.Keyword));
        var editor = Editor("", first, Offering("return", "result"));

        Type(editor, "re");

        editor.Completion.Items.Where(match => match.Item.Label == "return").Should().ContainSingle()
            .Which.Item.Kind.Should().Be(CodeCompletionKind.Keyword);
    }

    [Fact]
    public void ACopyThatDoesNotMatch_HidesNoCopyThatDoes()
    {
        // The first provider filters its Column by a text the word does not match; the second's
        // Column matches it, and is the one entry listed.
        var first = new Provider();
        first.Items.Add(new CodeCompletionItem("Column") { FilterText = "zzz" });
        var editor = Editor("", first, Offering("Column"));

        Type(editor, "Col");

        Labels(editor).Should().Equal("Column");
        editor.Completion.Items[0].Item.FilterText.Should().BeNull("it is the second provider's copy");
    }

    [Fact]
    public void TheSelectedEntry_IsResolvedOnce_AndShowsWhatItsProviderAdded()
    {
        var provider = new Provider { Resolver = item => item with { Documentation = $"about {item.Label}" } };
        provider.Items.Add(new CodeCompletionItem("Alpha"));
        provider.Items.Add(new CodeCompletionItem("Beta"));
        var editor = Editor("", provider);

        editor.Completion.Invoke();
        editor.Completion.Items[0].Item.Documentation.Should().Be("about Alpha");
        Key(editor, "ArrowDown");
        Key(editor, "ArrowUp");

        provider.Resolved.Should().Equal("Alpha", "Beta");
        editor.Completion.Items[1].Item.Documentation.Should().Be("about Beta");
    }

    // ---- the built-in providers -----------------------------------------------------------------

    [Fact]
    public async Task TheDocumentsWords_LeaveOutTheWordTyped_AndNumbers()
    {
        var document = CodeDocument.FromText("alpha beta 42 alpha\nbet");

        var list = await new CodeWordCompletionProvider().CompleteAsync(document, new CodePosition(1, 3),
            new CodeCompletionContext(CodeCompletionTrigger.Typing, CodeLanguages.PlainText), CancellationToken.None);

        list.Items.Select(item => item.Label).Should().Equal("alpha", "beta");
        list.Items.Should().OnlyContain(item => item.Kind == CodeCompletionKind.Text);
    }

    [Fact]
    public async Task TheDocumentsWords_AreReadNearestFirst_AndALongFileIsNotReadWhole()
    {
        // Two thousand lines of a hundred characters with their ends, each with a word of its own:
        // w0 to w1999. The word is typed at the start of the middle line.
        var document = CodeDocument.FromText(string.Join("\n",
            Enumerable.Range(0, 2000).Select(n => $"w{n}".PadRight(99))));

        var list = await new CodeWordCompletionProvider().CompleteAsync(document, new CodePosition(1000, 0),
            new CodeCompletionContext(CodeCompletionTrigger.Typing, CodeLanguages.PlainText), CancellationToken.None);

        var offered = list.Items.Select(item => int.Parse(item.Label[1..])).ToHashSet();
        offered.Should().Contain([999, 1001]).And.NotContain(1000, "it is the word being typed");
        offered.Should().NotContain([0, 1999], "the lines farthest from the caret are the ones left out");
        offered.Count.Should().BeLessThan(1000, "a part of the document is read, and not the whole of it");
        var reach = offered.Max(n => Math.Abs(n - 1000));
        Enumerable.Range(0, 2000).Where(n => n != 1000 && Math.Abs(n - 1000) < reach)
            .Should().OnlyContain(n => offered.Contains(n), "every line nearer the caret was read first");
    }

    [Fact]
    public async Task ALineLongerThanWhatAnAnswerReads_IsReadAroundTheCaret()
    {
        // One line of 40,000 words, about 270,000 characters, as a minified file has one: w0 to
        // w39999. The caret is at the start of w20000.
        var text = string.Join(" ", Enumerable.Range(0, 40000).Select(n => $"w{n}"));
        var caret = text.IndexOf(" w20000 ", StringComparison.Ordinal) + 1;

        var list = await new CodeWordCompletionProvider().CompleteAsync(CodeDocument.FromText(text),
            new CodePosition(0, caret),
            new CodeCompletionContext(CodeCompletionTrigger.Typing, CodeLanguages.PlainText), CancellationToken.None);

        var offered = list.Items.Select(item => item.Label).ToHashSet();
        offered.Should().Contain(["w19999", "w20001"]).And.NotContain("w20000", "it is the word being typed");
        offered.Should().NotContain(["w0", "w39999"], "the words far from the caret are the ones left out");
    }

    [Fact]
    public async Task AWordLongerThanWhatAnAnswerReads_IsSkippedNoFurtherThanTheWindow()
    {
        // A million letters as one word, the caret inside it, and two words after it: the window around
        // the caret starts inside the word, and its skip stops at the window's end, where it walked on
        // to the end of the word and read past it.
        var text = new string('a', 1_000_000) + " far1 far2";

        var list = await new CodeWordCompletionProvider().CompleteAsync(CodeDocument.FromText(text),
            new CodePosition(0, 500_000),
            new CodeCompletionContext(CodeCompletionTrigger.Typing, CodeLanguages.PlainText), CancellationToken.None);

        list.Items.Should().BeEmpty("the window holds part of the word being typed, and nothing else");
    }

    [Fact]
    public async Task TheLanguagesWords_AreOfferedWhereAWordStarts_AndNeverAfterADot()
    {
        var keywords = new CodeKeywordCompletionProvider();
        var context = new CodeCompletionContext(CodeCompletionTrigger.Typing, CodeLanguages.CSharp);

        var list = await keywords.CompleteAsync(CodeDocument.FromText("ret"), new CodePosition(0, 3), context,
            CancellationToken.None);
        var afterADot = await keywords.CompleteAsync(CodeDocument.FromText("x.ret"), new CodePosition(0, 5), context,
            CancellationToken.None);

        list.Items.Select(item => item.Label).Should().Contain(["return", "int", "null"],
            "the reserved words, the built-in types and the constants are one list");
        list.Items.Should().OnlyContain(item => item.Kind == CodeCompletionKind.Keyword);
        afterADot.Items.Should().BeEmpty();
    }

    [Fact]
    public void EveryLanguage_OffersTheWordsItColours()
    {
        CodeLanguages.Python.Keywords.Should().Contain(["def", "None", "str"]);
        CodeLanguages.Json.Keywords.Should().Equal("true", "false", "null");
        CodeLanguages.TypeScript.Keywords.Should().Contain(["function", "number", "undefined"]);
        CodeLanguages.PlainText.Keywords.Should().BeEmpty();
    }

    [Fact]
    public void TheBuiltIns_TogetherOfferTheLanguageAndTheDocument()
    {
        var editor = Editor("result = compute();\n", new CodeKeywordCompletionProvider(), new CodeWordCompletionProvider());

        Type(editor, "re");

        Labels(editor).Should().Contain(["readonly", "record", "ref", "required", "result", "return"]);
    }

    // ---- the real answer of a language service ----------------------------------------------------

    /// <summary>One answer Roslyn gave in the playground, recorded (Fixtures/roslyn-completions.fixture.json).</summary>
    private sealed record RecordedAnswer(string Name, string Line, int Caret, int ReplaceFrom, int ReplaceTo,
        List<RecordedItem> Items);

    private sealed record RecordedItem(string Label, string Kind, string? FilterText, string? SortText, bool Preselect);

    private sealed record Recording(string RecordedWith, List<RecordedAnswer> Answers);

    private static RecordedAnswer Recorded(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Directory.Build.props"))) dir = dir.Parent;
        var path = Path.Combine(dir!.FullName, "tests", "eQuantic.UI.Native.Engine.Tests", "Fixtures",
            "roslyn-completions.fixture.json");
        var recording = JsonSerializer.Deserialize<Recording>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        return recording.Answers.Single(answer => answer.Name == name);
    }

    /// <summary>
    /// Roslyn's answer played back as a provider would hand it over: its tags as kinds, its filter
    /// and sort texts, its preselection, and the span it replaces.
    /// </summary>
    private sealed class RecordedRoslyn(RecordedAnswer answer) : ICodeCompletionProvider
    {
        public IReadOnlyList<char> TriggerCharacters => ['.'];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation)
        {
            position.Column.Should().Be(answer.Caret, "the recording answers the caret it was recorded at");
            var replacing = new CodeRange(new CodePosition(position.Line, answer.ReplaceFrom),
                new CodePosition(position.Line, answer.ReplaceTo));
            return Task.FromResult(new CodeCompletionList(answer.Items.Select(item =>
                new CodeCompletionItem(item.Label, KindOf(item.Kind))
                {
                    FilterText = item.FilterText,
                    SortText = item.SortText,
                    Preselect = item.Preselect,
                    Replacing = replacing,
                }).ToList()));
        }

        private static CodeCompletionKind KindOf(string tag) => tag switch
        {
            "Method" or "ExtensionMethod" => CodeCompletionKind.Method,
            "Property" => CodeCompletionKind.Property,
            "Field" => CodeCompletionKind.Field,
            "Class" => CodeCompletionKind.Class,
            "Structure" => CodeCompletionKind.Struct,
            "Interface" => CodeCompletionKind.Interface,
            "Enum" => CodeCompletionKind.Enum,
            "EnumMember" => CodeCompletionKind.EnumMember,
            "Delegate" => CodeCompletionKind.Function,
            "Keyword" => CodeCompletionKind.Keyword,
            "Namespace" => CodeCompletionKind.Module,
            "Local" or "Parameter" => CodeCompletionKind.Variable,
            "Constant" => CodeCompletionKind.Constant,
            "Event" => CodeCompletionKind.Event,
            _ => CodeCompletionKind.Text,
        };
    }

    [Fact]
    public void RoslynsRecordedAnswer_AfterADot_OffersTheMembers_AndAcceptingOneWritesIt()
    {
        var answer = Recorded("after-a-dot");
        var editor = Editor(answer.Line.Remove(answer.Caret - 1, 1), new RecordedRoslyn(answer));
        editor.Selection = new CodeRange(new CodePosition(0, answer.Caret - 1));

        Type(editor, ".");

        Labels(editor).Should().Contain("Theme").And.HaveCount(answer.Items.Count);
        // Text(...) wants a string, and Roslyn preselects what gives one.
        SelectedLabel(editor).Should().Be("ToString");

        Type(editor, "Th");
        Labels(editor).Should().Equal("Theme");
        Key(editor, "Enter");

        editor.Document.Text.Should().Be("        Text(context.Theme);");
        editor.Caret.Should().Be(new CodePosition(0, 26));
    }

    [Fact]
    public void RoslynsRecordedAnswer_InAnExpression_OffersTheFactory_AndAcceptingItReplacesTheWord()
    {
        var answer = Recorded("in-an-expression");
        answer.Items.Should().HaveCountGreaterThan(2000, "a real answer in an expression is the whole scope");
        var editor = Editor(answer.Line.Remove(answer.ReplaceFrom, answer.Caret - answer.ReplaceFrom),
            new RecordedRoslyn(answer));
        editor.Selection = new CodeRange(new CodePosition(0, answer.ReplaceFrom));

        // The word arrives whole, as an input method commits it, so it is asked for where it was recorded.
        editor.HandleText("Col");

        Labels(editor).Should().Contain("Column");
        // Equal matches go by the provider's sort text: what is in scope before what would need a using.
        Labels(editor).Take(2).Should().Equal("CollectionExtensions", "Column");

        Type(editor, "u");
        SelectedLabel(editor).Should().Be("Column");
        Key(editor, "Enter");

        editor.Document.Text.Should().Be("        Column;");
        editor.Caret.Should().Be(new CodePosition(0, 14));
    }
}
