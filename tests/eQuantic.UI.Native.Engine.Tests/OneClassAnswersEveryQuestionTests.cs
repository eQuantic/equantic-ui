using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// One class is what answers for a language, about its completion, its signatures and all the rest. Two contracts with a member
/// of one name would share it: in .NET the class's own member serves both without a word, and in a page an explicit one beside it
/// has no name to be written under (EQ1007). So no two contracts of the editor name a member alike (#3016).
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public sealed class OneClassAnswersEveryQuestionTests
{
    /// <summary>What a language says when it speaks only of its completion's characters.</summary>
    private sealed class Language : ICodeCompletionProvider, ICodeSignatureProvider
    {
        public List<string> Asked { get; } = [];

        public IReadOnlyList<char> TriggerCharacters => ['.'];

        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
            CancellationToken cancellation)
        {
            Asked.Add($"names after {context.Character}");
            return Task.FromResult(new CodeCompletionList([new CodeCompletionItem("Grow", CodeCompletionKind.Method)]));
        }

        public Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position, CodeSignatureContext context,
            CancellationToken cancellation)
        {
            Asked.Add($"signatures after {context.Character}");
            return Task.FromResult<CodeSignatureHelp?>(new CodeSignatureHelp([new CodeSignature("void Grow(int by)")]));
        }
    }

    [Fact]
    public void NoTwoContractsOfTheEditor_NameAMemberAlike()
    {
        var contracts = typeof(ICodeCompletionProvider).Assembly.GetExportedTypes()
            .Where(type => type.IsInterface && type.Name.StartsWith("ICode", StringComparison.Ordinal)
                && type.Name.EndsWith("Provider", StringComparison.Ordinal))
            .ToList();
        contracts.Should().HaveCountGreaterThan(5, "a guard that reads no contract passes over anything");

        var shared = contracts
            .SelectMany(contract => contract.GetMembers().Select(member => member.Name).Where(name => !name.StartsWith("get_", StringComparison.Ordinal))
                .Distinct().Select(name => (Member: name, Contract: contract.Name)))
            .GroupBy(entry => entry.Member)
            .Where(name => name.Count() > 1)
            .Select(name => $"{name.Key}: {string.Join(", ", name.Select(entry => entry.Contract).Order(StringComparer.Ordinal))}");

        shared.Should().BeEmpty("a member carries the name of its question, since one class answers them all");
    }

    [Fact]
    public void ItsList_OpensOnItsOwnCharacter_AndItsSignaturesOnTheParenthesis()
    {
        var language = new Language();
        var editor = new CodeEditorController("circle", new CSharpLanguage());
        editor.Completion.Providers.Clear();
        editor.Completion.Providers.Add(language);
        editor.SignatureHelp.Providers.Add(language);
        editor.Selection = new CodeRange(editor.Document.End);

        editor.HandleText(".");
        language.Asked.Should().Equal("names after .");

        foreach (var typed in "Grow(") editor.HandleText(typed.ToString());
        language.Asked.Should().Contain("signatures after (");
        editor.SignatureHelp.IsOpen.Should().BeTrue();
    }
}
