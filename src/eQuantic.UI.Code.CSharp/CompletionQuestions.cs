using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis.Tags;
using Microsoft.CodeAnalysis.Completion;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>
/// What an editor asks of <see cref="CompletionService"/> for one file, and what it is answered: Roslyn's entries as the
/// editor's, and the entry selected with its documentation and its whole change.
/// </summary>
internal sealed class CompletionQuestions(CSharpFile file)
{
    /// <summary>The characters Roslyn answers for besides a letter: a member's dot, a space before what is expected (a value of
    /// an enum, a type after <c>new</c>, an attribute of a documentation comment), a call and an index whose argument is
    /// expected, a directive, an element of a documentation comment, a pointer's member, an alias's, and a value between
    /// quotes.</summary>
    public static readonly IReadOnlyList<char> Characters = ['.', ' ', '(', '[', '#', '<', '>', ':', '"'];

    /// <summary>What each entry handed out came from, for as long as an editor holds it.</summary>
    private readonly ConditionalWeakTable<CodeCompletionItem, CompletionEntry> _entries = [];

    public async Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
        CancellationToken cancellation)
    {
        var read = await file.ReadAsync(document, cancellation).ConfigureAwait(false);
        var service = CompletionService.GetService(read)!;
        var at = document.OffsetOf(position);
        var list = await service.GetCompletionsAsync(read, at, TriggerOf(document, position, context), cancellationToken: cancellation)
            .ConfigureAwait(false);
        // Roslyn opens a list in every call and every index, and Visual Studio shows it selecting nothing. An editor's Enter takes
        // the entry selected, and a call written over several lines starts with one: only a list that expects something opens.
        if (context.Character is '(' or '[' && !list.ItemsList.Any(IsExpected)) return CodeCompletionList.Empty;
        if (list.ItemsList.Count == 0) return CodeCompletionList.Empty;

        var replacing = DocumentChange.RangeOf(document, list.Span);
        // Where a name may be declared, a lambda's parameter, a character typed ends the name and takes no entry.
        IReadOnlyList<char>? accepting = list.SuggestionModeItem is null ? list.Rules.DefaultCommitCharacters : null;
        var items = new List<CodeCompletionItem>();
        foreach (var entry in list.ItemsList)
        {
            // A type whose namespace is not imported says the namespace beside it, and accepting it writes a `using` at the top
            // of the file, where an editor's entry cannot write.
            if (entry.IsComplexTextEdit && entry.InlineDescription.Length > 0) continue;
            var label = entry.DisplayTextPrefix + entry.DisplayText + entry.DisplayTextSuffix;
            var item = new CodeCompletionItem(label, KindOf(entry))
            {
                InsertText = label == entry.DisplayText ? null : entry.DisplayText,
                FilterText = entry.FilterText == label ? null : entry.FilterText,
                SortText = entry.SortText,
                Detail = entry.InlineDescription.Length == 0 ? null : entry.InlineDescription,
                Replacing = replacing,
                Preselect = IsExpected(entry),
                CommitCharacters = accepting is null ? null : AcceptingOf(entry, accepting),
            };
            _entries.Add(item, new CompletionEntry(read, document, position, entry));
            items.Add(item);
        }
        return new CodeCompletionList(items);
    }

    /// <summary><paramref name="item"/> with its signature, its documentation, and what it writes when that is more than a
    /// name.</summary>
    public async Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation)
    {
        if (!_entries.TryGetValue(item, out var entry)) return item;
        var service = CompletionService.GetService(entry.Read)!;
        var said = await service.GetDescriptionAsync(entry.Read, entry.Item, cancellation).ConfigureAwait(false);
        var (signature, words) = Split(said);
        var resolved = item with { Detail = signature ?? item.Detail, Documentation = words };
        if (!entry.Item.IsComplexTextEdit) return resolved;

        var change = await service.GetChangeAsync(entry.Read, entry.Item, cancellationToken: cancellation).ConfigureAwait(false);
        return Written(resolved, entry, change);
    }

    /// <summary>
    /// What asked: the character, when it is the last one typed and Roslyn answers for it, or the place alone. Roslyn answers a
    /// letter typed only when it is the first of its word, so a list asked for inside one asks for the place.
    /// </summary>
    private static CompletionTrigger TriggerOf(CodeDocument document, CodePosition position, CodeCompletionContext context)
    {
        var line = document.Line(position.Line);
        if (context.Character is not { } typed || position.Column == 0 || line[position.Column - 1] != typed)
            return CompletionTrigger.Invoke;
        var inside = CodeDocument.IsWordChar(typed) && position.Column > 1 && CodeDocument.IsWordChar(line[position.Column - 2]);
        return inside ? CompletionTrigger.Invoke : CompletionTrigger.CreateInsertionTrigger(typed);
    }

    /// <summary>Whether the place wants <paramref name="entry"/>: the type of the argument, of the value compared, of what is
    /// returned.</summary>
    private static bool IsExpected(CompletionItem entry) => entry.Rules.MatchPriority >= MatchPriority.Preselect;

    /// <summary>The characters that accept <paramref name="entry"/>: the list's, as the entry's own rules change them.</summary>
    private static IReadOnlyList<char> AcceptingOf(CompletionItem entry, IReadOnlyList<char> list)
    {
        var rules = entry.Rules.CommitCharacterRules;
        if (rules.IsDefaultOrEmpty) return list;
        IEnumerable<char> accepting = list;
        foreach (var rule in rules)
        {
            accepting = rule.Kind switch
            {
                CharacterSetModificationKind.Add => accepting.Union(rule.Characters),
                CharacterSetModificationKind.Remove => accepting.Except(rule.Characters),
                _ => rule.Characters,
            };
        }
        return accepting.ToList();
    }

    /// <summary>The first line of a description, the signature, and what follows it, the documentation.</summary>
    private static (string? Signature, string? Words) Split(CompletionDescription? said)
    {
        var text = (said?.Text ?? "").ReplaceLineEndings("\n").Trim();
        if (text.Length == 0) return (null, null);
        var end = text.IndexOf('\n');
        return end < 0 ? (text, null) : (text[..end].TrimEnd(), text[end..].Trim());
    }

    /// <summary>
    /// <paramref name="item"/> writing <paramref name="change"/>. A change with a place of its own for the caret is a snippet
    /// that ends there. Roslyn writes each line where the file wants it, and a snippet indents its lines by the line it goes on,
    /// so that much comes off them. A change that starts on another line is left out, and the entry writes its name.
    /// </summary>
    private static CodeCompletionItem Written(CodeCompletionItem item, CompletionEntry entry, CompletionChange change)
    {
        var replaced = DocumentChange.RangeOf(entry.Document, change.TextChange.Span);
        if (replaced.Start.Line != entry.Position.Line || replaced.End.Line != entry.Position.Line) return item;
        item = item with { Replacing = replaced };
        var text = change.TextChange.NewText ?? "";
        if (change.NewPosition is not { } caret) return item with { InsertText = text.ReplaceLineEndings("\n") };

        var line = entry.Document.Line(entry.Position.Line);
        var indent = "\n" + line[..(line.Length - line.TrimStart().Length)];
        var at = Math.Clamp(caret - change.TextChange.Span.Start, 0, text.Length);
        string Part(string part) => part.ReplaceLineEndings("\n").Replace(indent, "\n", StringComparison.Ordinal)
            .Replace("\\", "\\\\", StringComparison.Ordinal).Replace("$", "\\$", StringComparison.Ordinal).Replace("}", "\\}", StringComparison.Ordinal);
        return item with { Snippet = CodeSnippet.Parse(Part(text[..at]) + "$0" + Part(text[at..])) };
    }

    private static CodeCompletionKind KindOf(CompletionItem entry)
    {
        foreach (var tag in entry.Tags)
        {
            if (Kinds.TryGetValue(tag, out var kind)) return kind;
        }
        return CodeCompletionKind.Text;
    }

    private static readonly Dictionary<string, CodeCompletionKind> Kinds = new()
    {
        [WellKnownTags.Class] = CodeCompletionKind.Class,
        [WellKnownTags.Constant] = CodeCompletionKind.Constant,
        [WellKnownTags.Delegate] = CodeCompletionKind.Class,
        [WellKnownTags.Enum] = CodeCompletionKind.Enum,
        [WellKnownTags.EnumMember] = CodeCompletionKind.EnumMember,
        [WellKnownTags.Event] = CodeCompletionKind.Event,
        [WellKnownTags.ExtensionMethod] = CodeCompletionKind.Method,
        [WellKnownTags.Field] = CodeCompletionKind.Field,
        [WellKnownTags.File] = CodeCompletionKind.File,
        [WellKnownTags.Folder] = CodeCompletionKind.Folder,
        [WellKnownTags.Interface] = CodeCompletionKind.Interface,
        [WellKnownTags.Keyword] = CodeCompletionKind.Keyword,
        [WellKnownTags.Label] = CodeCompletionKind.Reference,
        [WellKnownTags.Local] = CodeCompletionKind.Variable,
        [WellKnownTags.Method] = CodeCompletionKind.Method,
        [WellKnownTags.Module] = CodeCompletionKind.Module,
        [WellKnownTags.Namespace] = CodeCompletionKind.Module,
        [WellKnownTags.Operator] = CodeCompletionKind.Operator,
        [WellKnownTags.Parameter] = CodeCompletionKind.Variable,
        [WellKnownTags.Property] = CodeCompletionKind.Property,
        [WellKnownTags.RangeVariable] = CodeCompletionKind.Variable,
        [WellKnownTags.Snippet] = CodeCompletionKind.Snippet,
        [WellKnownTags.Structure] = CodeCompletionKind.Struct,
        [WellKnownTags.TypeParameter] = CodeCompletionKind.TypeParameter,
    };
}
