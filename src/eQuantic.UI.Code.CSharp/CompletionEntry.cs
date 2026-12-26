using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Completion;

namespace eQuantic.UI.Code.CSharp;

/// <summary>Where an entry handed to an editor came from: Roslyn's <paramref name="Item"/>, in <paramref name="Read"/>, the file
/// as it was asked, which is <paramref name="Document"/> of the editor, at <paramref name="Position"/>.</summary>
internal sealed record CompletionEntry(Document Read, CodeDocument Document, CodePosition Position, CompletionItem Item);
