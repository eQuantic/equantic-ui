using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.QuickInfo;

namespace eQuantic.UI.Code.CSharp;

/// <summary>What Roslyn's quick info says of a place, as the editor's card draws it: the signature apart from the words.</summary>
internal static class HoverAnswer
{
    public static async Task<CodeHover?> OfAsync(Document read, CodeDocument document, int at, CancellationToken cancellation)
    {
        var said = await QuickInfoService.GetService(read)!.GetQuickInfoAsync(read, at, cancellation).ConfigureAwait(false);
        if (said is null) return null;

        string? signature = null;
        var words = new List<string>();
        foreach (var section in said.Sections)
        {
            var text = section.Text.ReplaceLineEndings("\n").Trim();
            if (text.Length == 0) continue;
            if (section.Kind == QuickInfoSectionKinds.Description) signature = text;
            else words.Add(text);
        }
        // A closing brace answers with the line that opened it, as a span and no words.
        if (signature is null && words.Count == 0) return null;
        return new CodeHover(DocumentChange.RangeOf(document, said.Span), string.Join("\n\n", words)) { Signature = signature };
    }
}
