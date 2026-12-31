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
        // What is not imported is typed whole too: `XmlWriter` is that type, and not the entry it begins. It is listed after every
        // name the file has, and a list cut short, as a server's is, leaves it out. So a character takes such an entry only where
        // the place wants it.
        var notImported = entries.Where(entry => IsNotImported(entry) && !IsSnippet(entry)).Select(entry => entry.DisplayText)
            .ToHashSet(StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();
        var items = new List<CodeCompletionItem>();
        foreach (var entry in entries)
        {
            // Roslyn's snippets say what they write where a namespace stands, and an editor has its own.
            if (IsSnippet(entry)) continue;
            // What is inside a string, a regular expression or a date's format, names nothing and carries no tag.
            var isEmbedded = entry.Tags.IsEmpty;
            var isOperator = entry.Tags.Contains(WellKnownTags.Operator);
            // What is more than a name is made for the entry selected alone: a class has a hundred members to override, and a word
            // three thousand types to import.
            var whole = entry.IsComplexTextEdit && !isEmbedded;
            CompletionChange? change = null;
            if (isEmbedded || (whole && (isOperator || entry.Tags.Contains(WellKnownTags.Keyword))))
            {
                change = await service.GetChangeAsync(read, entry, cancellationToken: cancellation).ConfigureAwait(false);
                if (!IsAtTheCaret(AtTheCaret(change, document, position, list.Span).Replaced, position)) continue;
                // `await` where it was typed is a keyword as any other.
                if (change.TextChanges is [var only] && only == new TextChange(list.Span, entry.DisplayText)) whole = false;
            }
            var isAway = IsNotImported(entry);
            var label = entry.DisplayTextPrefix + entry.DisplayText + entry.DisplayTextSuffix;
            var item = new CodeCompletionItem(label, KindOf(entry))
            {
                // `+` is an operator and a sign, two entries of one label that what they write tells apart. One a documentation
                // comment names is its own label.
                InsertText = isOperator && change is not null ? AtTheCaret(change, document, position, list.Span).Text : label == entry.DisplayText ? null : entry.DisplayText,
                FilterText = entry.FilterText == label ? null : entry.FilterText,
                SortText = isAway ? AfterEveryName : entry.SortText,
                Detail = entry.InlineDescription.Length == 0 ? null : entry.InlineDescription,
                Replacing = replacing,
                Preselect = IsExpected(entry),
                // A character typed after more than a name would go where the caret was left inside it.
                CommitCharacters = accepting is null || whole || IsSuggested(entry) || (!IsExpected(entry) && BeginsWithOneOf(notImported, entry.DisplayText))
                    ? null : AcceptingOf(entry, accepting),
                WrittenOnceResolved = whole,
            };
            // Its label is the pattern as it is read, and what is typed is the pattern as the string writes it, with its escapes.
            if (isEmbedded)
            {
                item = Written(item, document, position, list.Span, change!) with { FilterText = change!.TextChange.NewText };
                if (item.Snippet is not null) item = item with { CommitCharacters = null };
            }
            _entries.Add(item, new CompletionEntry(read, document, position, entry, list.Span));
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
        // The namespace stays beside a name that is not imported: it is what tells one `Timer` from the other, and what is written.
        var resolved = IsNotImported(entry.Item)
            ? item with { Documentation = words is null ? signature : signature + "\n" + words }
            : item with { Detail = signature ?? item.Detail, Documentation = words };
        if (!item.WrittenOnceResolved) return resolved;

        var change = await service.GetChangeAsync(entry.Read, entry.Placed(), cancellationToken: cancellation).ConfigureAwait(false);
        return Written(resolved, entry.Document, entry.Position, entry.Place, change);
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

    /// <summary>Whether <paramref name="entry"/> is a snippet of Roslyn's: <c>for</c>, beside the keyword.</summary>
    private static bool IsSnippet(CompletionItem entry) => entry.IsComplexTextEdit && entry.Tags.Contains(WellKnownTags.Snippet);

    /// <summary>Whether <paramref name="entry"/> is a type, or an extension method, of a namespace the file does not import. It says the
    /// namespace beside it, and accepting it writes the <c>using</c>.</summary>
    private static bool IsNotImported(CompletionItem entry) =>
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

    /// <summary>What an entry that is not imported is sorted by: after any name, one that starts with an accented letter too. Roslyn
    /// sorts each by a text of its own, and what a server's list says once for the entries alike would be said for each.</summary>
    private const string AfterEveryName = "\uFFFF";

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
    /// What <paramref name="change"/> writes at the caret, and what it writes away from it. A change that stands on the caret's line and
    /// stays on it is written there whole, as <c>await</c> before a call is. Of any other, the part at the caret is the entry's:
    /// the rest are the <c>using</c>s of the names it writes, the <c>async</c> of the method it awaits in, or what goes before a
    /// call that starts on a line above. So is it on one line when that part takes the place of the word typed alone,
    /// <paramref name="place"/>: an entry is written at every caret, and a method that goes with it is not every caret's.
    /// </summary>
    private static (CodeRange Replaced, string Text, int? Caret, List<CodeTextEdit> Away) AtTheCaret(CompletionChange change, CodeDocument document,
        CodePosition position, TextSpan place)
    {
        var whole = change.TextChange;
        var replaced = DocumentChange.RangeOf(document, whole.Span);
        var isOnLine = replaced.Start.Line == position.Line && replaced.End.Line == position.Line;
        var at = document.OffsetOf(position);
        // Of a name typed where a `using` goes, at the top of a file that has none, both parts are there: the name is the last.
        var here = change.TextChanges.LastOrDefault(part => part.Span.Start <= at && at <= part.Span.End, new TextChange(new TextSpan(at, 0), ""));
        if (change.TextChanges.Length < 2 || (isOnLine && here.Span != place && !whole.NewText!.Contains('\n')))
            return (replaced, whole.NewText ?? "", change.NewPosition - whole.Span.Start, []);

        var before = change.TextChanges.Where(part => part != here && part.Span.End <= here.Span.Start).Sum(part => part.NewText!.Length - part.Span.Length);
        var away = change.TextChanges.Where(part => part != here)
            .Select(part => new CodeTextEdit(DocumentChange.RangeOf(document, part.Span), part.NewText!.ReplaceLineEndings("\n"))).ToList();
        return (DocumentChange.RangeOf(document, here.Span), here.NewText ?? "", change.NewPosition - before - here.Span.Start, away);
    }

    /// <summary>Whether <paramref name="replaced"/> is a stretch of the caret's line with the caret in it, which is all an editor's entry
    /// takes the place of. A sign before a chain of calls of several lines replaces them all.</summary>
    private static bool IsAtTheCaret(CodeRange replaced, CodePosition position) =>
        replaced.Start.Line == position.Line && replaced.End.Line == position.Line && replaced.Start <= position && position <= replaced.End;

    /// <summary>
    /// <paramref name="item"/> writing <paramref name="change"/>. A change with a place of its own for the caret is a snippet that
    /// ends there.
    /// <para>
    /// Roslyn indents by four spaces a level, counted from the margin, whatever the file indents with. A snippet's lines go under
    /// the line they are written on, and a tab at the start of one is the editor's own step, so what is left of each line is how
    /// deep it is under the first.
    /// </para>
    /// </summary>
    private static CodeCompletionItem Written(CodeCompletionItem item, CodeDocument document, CodePosition position, TextSpan place, CompletionChange change)
    {
        var (replaced, text, caret, away) = AtTheCaret(change, document, position, place);
        // Roslyn answers a change of nothing at the top of the file for a provider of its that failed. The name alone would be code
        // that does not compile, with nothing said of it.
        if (!IsAtTheCaret(replaced, position)) throw new InvalidOperationException($"No change was made for '{item.Label}'.");
        if (away.Count > 0) item = item with { AdditionalEdits = away };
        if (caret is not { } left) return item with { Replacing = replaced, InsertText = text.ReplaceLineEndings("\n") };

        var at = Math.Clamp(left, 0, text.Length);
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
