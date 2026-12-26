using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A page's editor asks one class about a language, its completion and its signatures alike, each with characters of its own.
/// Both contracts once named theirs <c>TriggerCharacters</c>, and a class that answered them apart could not be written (#3016).
/// </summary>
public sealed class ALanguageOnAPageTests
{
    [Fact]
    public void OneClass_AnswersCompletionAndSignatures_WithTheCharactersOfEach()
    {
        using var solution = new Solution();
        solution.App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Screens/Script.cs", """
                using System.Collections.Generic;
                using System.Threading;
                using System.Threading.Tasks;
                using eQuantic.UI.Code;
                using eQuantic.UI.Components;
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                public sealed class Script : StatelessComponent
                {
                    private readonly ScriptLanguage _language = new();

                    public override VisualNode Build(ComponentContext context) =>
                        new CodeEditor("", "script") { Completions = [_language], SignatureProviders = [_language] };
                }

                public sealed class ScriptLanguage : ICodeCompletionProvider, ICodeSignatureProvider
                {
                    public IReadOnlyList<char> TriggerCharacters => ['.', ':'];

                    public IReadOnlyList<char> SignatureTriggerCharacters => ['(', '['];

                    public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
                        CancellationToken cancellation) => Task.FromResult(new CodeCompletionList([]));

                    public Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position, CodeSignatureContext context,
                        CancellationToken cancellation) => Task.FromResult<CodeSignatureHelp?>(null);
                }
                """),
        ]);

        var built = solution.Build();

        built.Failed.Should().BeFalse("one class answers for a language in a page too:\n{0}", built.Errors);
        var twin = built.Module("ScriptLanguage")!;
        twin.Should().MatchRegex(@"get triggerCharacters\(\)[^{]*\{\s*return \['\.', ':'\]");
        twin.Should().MatchRegex(@"get signatureTriggerCharacters\(\)[^{]*\{\s*return \['\(', '\['\]");
        twin.Should().Contain("signatureRetriggerCharacters", "the comma is the contract's own, and the class carries it");
    }
}
