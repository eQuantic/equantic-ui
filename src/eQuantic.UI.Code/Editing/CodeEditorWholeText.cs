using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The whole text a code editor's controller answered last (#2262): a shell's reader asks for it every frame, and only an
/// edit changes the answer, which is another document. One text is kept for each controller and none for a document, since
/// the history holds many documents and would hold every version of a file twice.
/// <para>
/// It is kept here and not in the controller, whose fields cross to the browser, where nothing asks for it.
/// </para>
/// </summary>
[ServerOnly]
internal sealed class CodeEditorWholeText
{
    private static readonly ConditionalWeakTable<CodeEditorController, CodeEditorWholeText> Kept = [];

    private CodeDocument? _document;
    private string _text = "";

    /// <summary>The text of the document <paramref name="controller"/> holds, joined once for each document.</summary>
    public static string Of(CodeEditorController controller)
    {
        var kept = Kept.GetOrCreateValue(controller);
        if (!ReferenceEquals(kept._document, controller.Document))
        {
            kept._document = controller.Document;
            kept._text = controller.Document.Text;
        }
        return kept._text;
    }
}
