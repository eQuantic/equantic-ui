using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.Completion;
using Microsoft.CodeAnalysis.Tags;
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
            // What is more than a name is made for the entry selected alone: a class has a hundred members to override.
            var whole = entry.IsComplexTextEdit;
            if (whole && entry.Tags.Contains(WellKnownTags.Keyword))
            {
                // `await` goes before the call it was typed after, and where that is on another line it cannot be written. In a
                // method that is not `async` yet it is a keyword as any other, and the method is for a person to change.
                var change = await service.GetChangeAsync(read, entry, cancellationToken: cancellation).ConfigureAwait(false);
                whole = IsOnLine(document, position, change);
                if (!whole && !change.TextChanges.Contains(new TextChange(list.Span, entry.DisplayText))) continue;
            }
            var item = new CodeCompletionItem(label, KindOf(entry))
            {
                InsertText = label == entry.DisplayText ? null : entry.DisplayText,
                FilterText = entry.FilterText == label ? null : entry.FilterText,
                SortText = entry.SortText,
                Detail = entry.InlineDescription.Length == 0 ? null : entry.InlineDescription,
                Replacing = replacing,
                Preselect = IsExpected(entry),
                // A character typed after more than a name would go where the caret was left inside it.
                CommitCharacters = accepting is null || whole ? null : AcceptingOf(entry, accepting),
                WrittenOnceResolved = whole,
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
        if (!item.WrittenOnceResolved) return resolved;

        var change = await service.GetChangeAsync(entry.Read, entry.Item, cancellationToken: cancellation).ConfigureAwait(false);
        return Written(resolved, entry.Document, entry.Position, WithoutUsings(change, entry));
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
    /// <paramref name="change"/> without the <c>using</c>s it adds at the top of the file, where an editor's entry cannot write: a
    /// member that names a type of a namespace not imported is written, and the namespace is a person's to import.
    /// </summary>
    private static CompletionChange WithoutUsings(CompletionChange change, CompletionEntry entry)
    {
        if (LineOf(change.TextChange) == entry.Position.Line) return change;
        var member = change.TextChanges.LastOrDefault(part => LineOf(part) == entry.Position.Line);
        if (member.NewText is null) return change;
        var above = change.TextChanges.Where(part => part.Span.End <= member.Span.Start && part != member).Sum(part => part.NewText!.Length - part.Span.Length);
        return CompletionChange.Create(member, [member], change.NewPosition - above, change.IncludesCommitCharacter);

        int LineOf(TextChange part) => entry.Document.PositionOf(part.Span.Start).Line;
    }

    /// <summary>
    /// <paramref name="item"/> writing <paramref name="change"/>. A change with a place of its own for the caret is a snippet that
    /// ends there.
    /// <para>
    /// Roslyn indents by four spaces a level, counted from the margin, whatever the file indents with. A snippet's lines go under
    /// the line they are written on, and a tab at the start of one is the editor's own step, so what is left of each line is how
    /// deep it is under the first.
    /// </para>
    /// </summary>
    private static CodeCompletionItem Written(CodeCompletionItem item, CodeDocument document, CodePosition position, CompletionChange change)
    {
        if (!IsOnLine(document, position, change)) return item;
        var replaced = DocumentChange.RangeOf(document, change.TextChange.Span);
        var text = change.TextChange.NewText ?? "";
        if (change.NewPosition is not { } caret) return item with { Replacing = replaced, InsertText = text.ReplaceLineEndings("\n") };

        var at = Math.Clamp(caret - change.TextChange.Span.Start, 0, text.Length);
        var line = document.Line(position.Line);
        var margin = line.Length - line.TrimStart().Length;
        if (replaced.Start.Column <= margin)
        {
            // The line's own indentation stays as it is.
            replaced = new CodeRange(new CodePosition(position.Line, margin), replaced.End);
            var spaces = text.Length - text.TrimStart(' ').Length;
            text = text[spaces..];
            at = Math.Max(0, at - spaces);
        }
        var under = Indentation.Matches(text).Select(indent => indent.Groups[1].Length).DefaultIfEmpty(0).Min();
        string Part(string part) => Indentation.Replace(part.ReplaceLineEndings("\n"), indent => "\n" + Deeper(indent.Groups[1].Length - under))
            .Replace("\\", "\\\\", StringComparison.Ordinal).Replace("$", "\\$", StringComparison.Ordinal).Replace("}", "\\}", StringComparison.Ordinal);
        return item with { Replacing = replaced, Snippet = CodeSnippet.Parse(Part(text[..at]) + "$0" + Part(text[at..])) };
    }

    /// <summary>Whether <paramref name="change"/> takes the place of nothing but the line of <paramref name="position"/>, which is
    /// where an editor's entry writes.</summary>
    private static bool IsOnLine(CodeDocument document, CodePosition position, CompletionChange change)
    {
        var replaced = DocumentChange.RangeOf(document, change.TextChange.Span);
        return replaced.Start.Line == position.Line && replaced.End.Line == position.Line;
    }

    private static string Deeper(int spaces) => new string('\t', spaces / 4) + new string(' ', spaces % 4);

    /// <summary>The spaces a line that says something starts with.</summary>
    private static readonly Regex Indentation = new(@"\n( *)(?=[^ \r\n]|$)", RegexOptions.CultureInvariant);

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
