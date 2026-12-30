using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>A list as it crosses (#2937).</summary>
public class CodeListingTests
{
    [Fact]
    public void EntriesThatDifferInTheirLabelAlone_ShareAShape_AndNoOthersDo()
    {
        static CodeCompletionItem Item(string label, string detail, string accepting) =>
            new(label, CodeCompletionKind.Method) { Detail = detail, CommitCharacters = [.. accepting] };
        CodeCompletionItem[] items =
        [
            Item("Save", "void", " ("), Item("SaveAs", "void", " ("), Item("SaveAsync", "Task", " ("), Item("Saved", "void", ";"),
            Item("Saves", "void", " (") with { CommitCharacters = null }, Item("SaveAll", "void", " (") with { SortText = "0" },
            Item("SaveIn", "void", " (") with { Snippet = CodeSnippet.Parse("In($1)") }, Item("SaveTo", "void", " (") with { Snippet = CodeSnippet.Parse("In($1)") },
        ];

        var listing = CodeListing.Of(items, isIncomplete: false);

        listing.Shape.Should().Equal(0, 0, 1, 2, 3, 4, 5, 5);
        listing.Whole().Items.Should().BeEquivalentTo(items, options => options.WithStrictOrdering());
    }

    [Fact]
    public void AnEntryIsMatched_WithWhatItWouldReplace()
    {
        // The word is "co", and both entries stand in place of "--co".
        var document = CodeDocument.FromText("run --co");
        var replaced = new CodeRange(new CodePosition(0, 4), new CodePosition(0, 8));
        var list = new CodeCompletionList(
        [
            new CodeCompletionItem("--config") { Replacing = replaced }, new CodeCompletionItem("continue") { Replacing = replaced },
            new CodeCompletionItem("copy"),
        ]);

        var (items, isIncomplete) = CodeListing.Best(list, document, new CodePosition(0, 8), 10);

        items.Select(item => item.Label).Should().Equal("--config", "copy");
        isIncomplete.Should().BeFalse();
    }
}
