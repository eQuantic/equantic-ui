using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Code;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The entry's completion of the catalogue's names (#989, 7d): where the caret ends a name that stands where an operand
/// may start, the names that start with it, case aside, each written with its opening parenthesis, as Excel lists them
/// by prefix only. Every answer is incomplete, so it is asked again as the name changes.
/// </summary>
internal sealed class FormulaCompletion : ICodeCompletionProvider
{
    private readonly FormulaEntryAssist _assist;

    public FormulaCompletion(FormulaEntryAssist assist) => _assist = assist;

    public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
        CodeCompletionContext context, CancellationToken cancellation) =>
        Task.FromResult(_assist.Names(document.Text, position));
}
