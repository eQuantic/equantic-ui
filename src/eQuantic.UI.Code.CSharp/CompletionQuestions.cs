using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Completion;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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
        if (list.ItemsList.Count == 0) return CodeCompletionList.Empty;
        // After `new` the type expected is a tuple's too, which C# makes with parentheses alone. A space opened the list for it.
        var entries = list.ItemsList.Where(entry => !IsTuple(entry)).ToList();
        if (entries.Count < list.ItemsList.Count && context.Character is ' ') return CodeCompletionList.Empty;
        // Roslyn opens a list at every argument, of everything the place can name, and Visual Studio shows it selecting nothing. An
        // editor's selects its first, and a call written over several lines breaks there: only one that expects something opens.
        if (!entries.Any(IsExpected) && await BeginsAnArgumentAsync(read, at, context.Character, cancellation).ConfigureAwait(false))
            return CodeCompletionList.Empty;

        var replacing = DocumentChange.RangeOf(document, list.Span);
        // Where a name may be declared, a lambda's parameter, a character typed ends the name and takes no entry.
        IReadOnlyList<char>? accepting = list.SuggestionModeItem is null ? list.Rules.DefaultCommitCharacters : null;
        // What is not offered is still typed: `Socket`, whole, is the type nobody imported, and not the entry it begins. So a
        // character takes such an entry only where the place wants it.
        var unlisted = entries.Where(entry => IsUnlisted(entry) && !entry.Tags.Contains(WellKnownTags.Snippet)).Select(entry => entry.DisplayText)
            .ToHashSet(StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();
        var items = new List<CodeCompletionItem>();
        foreach (var entry in entries)
        {
            if (IsUnlisted(entry)) continue;
            // What is inside a string, a regular expression or a date's format, names nothing and carries no tag.
            var isEmbedded = entry.Tags.IsEmpty;
            var isOperator = entry.Tags.Contains(WellKnownTags.Operator);
            // What is more than a name is made for the entry selected alone: a class has a hundred members to override.
            var whole = entry.IsComplexTextEdit && !isEmbedded;
            CompletionChange? change = null;
            if (isEmbedded || (whole && (isOperator || entry.Tags.Contains(WellKnownTags.Keyword))))
            {
                change = await service.GetChangeAsync(read, entry, cancellationToken: cancellation).ConfigureAwait(false);
                // `await` where it was typed is a keyword as any other, and in a method that is not `async` yet the method is for a
                // person to change.
                if (change.TextChanges.Contains(new TextChange(list.Span, entry.DisplayText))) whole = false;
                // After a dot `await` goes before the call, and so does a conversion: where that is on another line, or takes the
                // method with it, it cannot be written.
                else if (!IsOnLine(document, position, change) || MakesItsMethodAsync(change)) continue;
            }
            var label = entry.DisplayTextPrefix + entry.DisplayText + entry.DisplayTextSuffix;
            var item = new CodeCompletionItem(label, KindOf(entry))
            {
                // `+` is an operator and a sign, two entries of one label that what they write tells apart. One a documentation
                // comment names is its own label.
                InsertText = isOperator && change is not null ? change.TextChange.NewText : label == entry.DisplayText ? null : entry.DisplayText,
                FilterText = entry.FilterText == label ? null : entry.FilterText,
                SortText = entry.SortText,
                Detail = entry.InlineDescription.Length == 0 ? null : entry.InlineDescription,
                Replacing = replacing,
                Preselect = IsExpected(entry),
                // A character typed after more than a name would go where the caret was left inside it.
                CommitCharacters = accepting is null || whole || IsSuggested(entry) || (!IsExpected(entry) && BeginsWithOneOf(unlisted, entry.DisplayText))
                    ? null : AcceptingOf(entry, accepting),
                WrittenOnceResolved = whole,
            };
            // Its label is the pattern as it is read, and what is typed is the pattern as the string writes it, with its escapes.
            if (isEmbedded)
            {
                item = Written(item, document, position, change!) with { FilterText = change!.TextChange.NewText };
                if (item.Snippet is not null) item = item with { CommitCharacters = null };
            }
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
        var (signature, words) = Split(said, entry.Item);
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

    /// <summary>Whether the character typed begins an argument: a parenthesis, a bracket, or the space after one or after a
    /// comma.</summary>
    private static async Task<bool> BeginsAnArgumentAsync(Document read, int at, char? typed, CancellationToken cancellation)
    {
        if (typed is '(' or '[') return true;
        if (typed is not ' ' || await read.GetSyntaxRootAsync(cancellation).ConfigureAwait(false) is not { } root) return false;
        return root.FindToken(at - 1).Parent is BaseArgumentListSyntax or AttributeArgumentListSyntax;
    }

    /// <summary>Whether the place wants <paramref name="entry"/>: the type of the argument, of the value compared, of what is
    /// returned.</summary>
    private static bool IsExpected(CompletionItem entry) => entry.Rules.MatchPriority >= MatchPriority.Preselect;

    /// <summary>
    /// Whether <paramref name="entry"/> is left out. A type whose namespace is not imported says the namespace beside it, and
    /// accepting it writes a <c>using</c> at the top of the file, where an editor's entry cannot write. Roslyn's snippets say what
    /// they write there, and an editor has its own.
    /// </summary>
    private static bool IsUnlisted(CompletionItem entry) =>
        entry.IsComplexTextEdit && entry.InlineDescription.Length > 0 && !entry.Tags.IsEmpty && !entry.Tags.Contains(WellKnownTags.Operator);

    /// <summary>Whether one of <paramref name="names"/> is the beginning of <paramref name="label"/>, and not all of it.</summary>
    private static bool BeginsWithOneOf(HashSet<string>.AlternateLookup<ReadOnlySpan<char>> names, string label)
    {
        for (var length = 2; length < label.Length; length++)
        {
            if (names.Contains(label.AsSpan(0, length))) return true;
        }
        return false;
    }

    /// <summary>Whether <paramref name="entry"/> is a tuple's type, <c>(int, string)</c>.</summary>
    private static bool IsTuple(CompletionItem entry) =>
        entry.DisplayText.StartsWith('(') && entry.Tags.Contains(WellKnownTags.Structure);

    /// <summary>Whether <paramref name="entry"/> is preferred and no more, as a date's format is: Roslyn says of one that it
    /// must not get in the way of what is typed, so no character takes it.</summary>
    private static bool IsSuggested(CompletionItem entry) =>
        IsExpected(entry) && entry.Rules.SelectionBehavior == CompletionItemSelectionBehavior.SoftSelection;

    /// <summary>
    /// The characters that accept <paramref name="entry"/>: the list's, as the entry's own rules change them. A bracket and a brace
    /// take no type expected after <c>new</c>, whatever its rules say: <c>new [] { 1 }</c> and <c>new { A = 1 }</c> have a type of
    /// their own, and written with the one expected they are another array, or the object of another overload.
    /// </summary>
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
        return (IsExpected(entry) ? accepting.Except(['[', '{']) : accepting).ToList();
    }

    /// <summary>The first line of a description, the signature, and what follows it, the documentation. An entry that names
    /// nothing has no signature.</summary>
    private static (string? Signature, string? Words) Split(CompletionDescription? said, CompletionItem entry)
    {
        var text = (said?.Text ?? "").ReplaceLineEndings("\n").Trim();
        if (text.Length == 0) return (null, null);
        if (entry.Tags.IsEmpty) return (null, text);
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

    /// <summary>Whether <paramref name="change"/> writes <c>async</c>, on the method or the lambda it is in.</summary>
    private static bool MakesItsMethodAsync(CompletionChange change) =>
        change.TextChanges.Any(part => part.NewText!.StartsWith("async", StringComparison.Ordinal));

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
