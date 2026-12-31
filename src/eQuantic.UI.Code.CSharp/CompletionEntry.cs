using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Completion;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>Where an entry handed to an editor came from: Roslyn's <paramref name="Item"/>, in <paramref name="Read"/>, the file
/// as it was asked, which is <paramref name="Document"/> of the editor, at <paramref name="Position"/>, over
/// <paramref name="Place"/>.</summary>
internal sealed record CompletionEntry(Document Read, CodeDocument Document, CodePosition Position, CompletionItem Item, TextSpan Place)
{
    /// <summary>
    /// The entry as its own list placed it, to ask Roslyn what it writes.
    /// <para>
    /// For a type no file imported, Roslyn keeps one entry in the process and gives it to every list, and each list writes its
    /// place on it. A list asked since, in this file or in another person's, has moved it: what it writes would go there, and a
    /// place past this file's end throws, which turns off what offers those types until the process ends.
    /// </para>
    /// </summary>
    public CompletionItem Placed()
    {
        // Roslyn copies an entry for a sort text that is another, and nothing reads it here.
        var own = Item.WithSortText(Item.SortText + " ");
        Move(own, Place);
        return own;
    }

    /// <summary>Roslyn's own way to place an entry, which its public members took away.</summary>
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Span")]
    private static extern void Move(CompletionItem entry, TextSpan place);
}
