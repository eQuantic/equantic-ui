using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The reconciler retains a stateful component across a parent rebuild and hands it the fresh node
/// through <see cref="UiComponent.AdoptConfig"/>. The base implementation does nothing — right for a
/// component whose props never change, and silently wrong for one whose props do.
/// <para>
/// The CodeEditor was the second kind and had no override. A page that recomputed its decorations
/// (diagnostics as you type) built a new node with them; the reconciler kept the retained instance,
/// dropped that node, and the editor drew the first frame's configuration forever. Nothing failed,
/// nothing logged — the underlines simply never appeared.
/// </para>
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeEditorAdoptConfigTests
{
    private static CodeEditor Editor(IReadOnlyList<CodeDecoration>? marks = null, string? search = null) =>
        new("var x = 1;", "csharp") { Decorations = marks ?? [], Search = search is null ? null : new CodeSearch(search) };

    private static CodeDecoration Squiggle(int line) =>
        new(new CodeRange(new CodePosition(line, 0), new CodePosition(line, 4)), CodeDecorationKind.Squiggle);

    [Fact]
    public void FreshDecorations_ReachTheRetainedInstance()
    {
        var retained = Editor();
        retained.Decorations.Should().BeEmpty();

        retained.AdoptConfig(Editor([Squiggle(3)]));

        retained.Decorations.Should().ContainSingle()
            .Which.Kind.Should().Be(CodeDecorationKind.Squiggle);
    }

    /// <summary>Decorations that went away have to go away — an underline for a mistake the author
    /// already fixed is worse than none.</summary>
    [Fact]
    public void DecorationsThatCleared_AreCleared()
    {
        var retained = Editor([Squiggle(3), Squiggle(7)]);

        retained.AdoptConfig(Editor());

        retained.Decorations.Should().BeEmpty();
    }

    [Fact]
    public void OtherConfigTravelsToo()
    {
        var retained = Editor();

        retained.AdoptConfig(Editor(search: "needle"));

        retained.Search.Should().Be(new CodeSearch("needle"));
    }

    /// <summary>What is said inside the lines (#1124), and whether it is, are the page's as it is now.</summary>
    [Fact]
    public void WhatIsSaidInsideTheLines_Travels()
    {
        var retained = Editor();
        var fresh = Editor();
        fresh.ShowInlayHints = false;
        fresh.InlayHintProviders = [new NoHints()];

        retained.AdoptConfig(fresh);

        retained.ShowInlayHints.Should().BeFalse();
        retained.InlayHintProviders.Should().BeSameAs(fresh.InlayHintProviders);
    }

    /// <summary>Whether the brackets are coloured and the guides drawn (#1125) is the page's as it is now.</summary>
    [Fact]
    public void WhatIsDrawnOfTheStructure_Travels()
    {
        var retained = Editor();
        var fresh = Editor();
        fresh.ColorBrackets = false;
        fresh.ShowIndentGuides = false;

        retained.AdoptConfig(fresh);

        (retained.ColorBrackets, retained.ShowIndentGuides).Should().Be((false, false));
    }

    /// <summary>Whether the scopes around the view stay over it (#1126) is the page's as it is now.</summary>
    [Fact]
    public void WhetherTheScopesArePinned_Travels()
    {
        var retained = Editor();
        var fresh = Editor();
        fresh.PinScopes = false;

        retained.AdoptConfig(fresh);

        retained.PinScopes.Should().BeFalse();
    }

    private sealed class NoHints : ICodeInlayHintProvider
    {
        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeInlayHint>?>(null);
    }

    /// <summary>What washes and renames a name (#1121), and who hears of the edits elsewhere, are the page's as it is
    /// now.</summary>
    [Fact]
    public void WhatWashesAndRenames_Travels()
    {
        var retained = Editor();
        var fresh = Editor();
        var heard = 0;
        fresh.HighlightOccurrences = false;
        fresh.OccurrenceProviders = [new CodeWordOccurrenceProvider()];
        fresh.RenameProviders = [new NoRename()];
        fresh.OnEditRequested = _ => heard++;

        retained.AdoptConfig(fresh);

        retained.HighlightOccurrences.Should().BeFalse();
        retained.OccurrenceProviders.Should().BeSameAs(fresh.OccurrenceProviders);
        retained.RenameProviders.Should().BeSameAs(fresh.RenameProviders);
        retained.OnEditRequested!([]);
        heard.Should().Be(1);
    }

    /// <summary>What offers actions and what formats (#1122) are the page's as it is now.</summary>
    [Fact]
    public void WhatOffersActionsAndFormats_Travels()
    {
        var retained = Editor();
        var fresh = Editor();
        fresh.ActionProviders = [new Nothing()];
        fresh.FormattingProviders = [new Nothing()];

        retained.AdoptConfig(fresh);

        retained.ActionProviders.Should().BeSameAs(fresh.ActionProviders);
        retained.FormattingProviders.Should().BeSameAs(fresh.FormattingProviders);
    }

    private sealed class Nothing : ICodeActionProvider, ICodeFormattingProvider
    {
        public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeAction>>([]);

        public Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeTextEdit>?>(null);
    }

    private sealed class NoRename : ICodeRenameProvider
    {
        public Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
            Task.FromResult<CodeRenameTarget?>(null);

        public Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
            CancellationToken cancellation) => Task.FromResult<CodeRenameEdits?>(null);
    }

    /// <summary>
    /// The one that must NOT travel. The editor takes its text when it opens and the document is
    /// its own from then on — that is what `Initial` means. Adopting it would overwrite whatever
    /// someone is typing on every parent rebuild, which for a page that rebuilds on each keystroke
    /// means it would overwrite them constantly.
    /// </summary>
    [Fact]
    public void TheInitialCode_IsNeverAdopted()
    {
        var retained = new CodeEditor("what the author has been typing", "csharp");

        retained.AdoptConfig(new CodeEditor("the page's stale first value", "csharp"));

        retained.InitialCode.Should().Be("what the author has been typing");
    }

    /// <summary>A different component at the same position is not this one — adopting from it would
    /// scramble the configuration rather than leave it alone.</summary>
    [Fact]
    public void AForeignComponent_ChangesNothing()
    {
        var retained = Editor([Squiggle(1)], search: "keep");

        retained.AdoptConfig(new TextInput("unrelated"));

        retained.Decorations.Should().ContainSingle();
        retained.Search.Should().Be(new CodeSearch("keep"));
    }
}
