using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// A language service that says what nobody wrote inside the lines of a document (#1124), LSP's <c>inlayHint</c>: the name
/// of the parameter an argument is given to, the type a name was inferred to have. It is asked about the lines in view and
/// the ones around them, as the document opens, as the view leaves them and after an edit.
/// </summary>
[NotAService]
public interface ICodeInlayHintProvider
{
    /// <summary>
    /// The hints of <paramref name="document"/> in <paramref name="range"/>, which is whole lines. Two at one place are drawn
    /// in the order they are answered in, and one outside the range is left out. Null says there are none, as an empty
    /// answer does.
    /// </summary>
    Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation);
}
