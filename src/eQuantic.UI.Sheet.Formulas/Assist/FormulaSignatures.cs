using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Code;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The entry's hint of the call being typed (#989, 7d): the innermost call around the caret, its parameters in the
/// culture's punctuation with the one the caret is on marked. Asked again at once when the culture's list separator is
/// typed, and after the session's pause at every other edit or move, so it follows the caret.
/// </summary>
internal sealed class FormulaSignatures : ICodeSignatureProvider
{
    private readonly FormulaEntryAssist _assist;

    public FormulaSignatures(FormulaEntryAssist assist) => _assist = assist;

    public IReadOnlyList<char> SignatureRetriggerCharacters => [_assist.Dialect.ListSeparator[0]];

    public Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position,
        CodeSignatureContext context, CancellationToken cancellation) =>
        Task.FromResult(_assist.Hint(document.Text, position));
}
