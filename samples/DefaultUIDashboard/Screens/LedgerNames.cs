using eQuantic.UI.Code;

namespace DefaultUIDashboard.Screens;

/// <summary>
/// Where a name of the code screen's file is defined and used, for F12, ⌘F12, ⇧F12 and ⌘ over a name, the places
/// washed while the caret rests on one, and F2 to rename it, read from the text and from what <see cref="LedgerSymbols"/> declares: a member of the class the caret is in before one
/// of any other, a class by its name, an override's implementations in every class, and every whole word
/// for the references. A name the file uses and does not declare (<c>DateTime</c>, <c>ToString</c>) is defined in
/// another document, which the screen is asked to open, and cannot be renamed. A language server answers the same
/// questions for a real app, as LSP's <c>textDocument/definition</c>, <c>references</c>, <c>documentHighlight</c> and
/// <c>rename</c>.
/// </summary>
public sealed class LedgerNames : ICodeDefinitionProvider, ICodeReferenceProvider, ICodeOccurrenceProvider, ICodeRenameProvider
{
    private readonly LedgerSymbols _symbols;

    public LedgerNames(LedgerSymbols symbols) => _symbols = symbols;

    /// <summary>The framework's names the file uses, each defined in the framework's own source.</summary>
    private static readonly string[] Framework =
        ["DateTime", "List", "ArgumentOutOfRangeException", "Sum", "ToString", "decimal", "string", "Object"];

    public async Task<IReadOnlyList<CodeLocation>> DefinitionsAsync(CodeDocument document, CodePosition position,
        CodeDefinitionKind kind, CancellationToken cancellation)
    {
        if (NameAt(document, position) is not { } name) return [];
        var outline = await _symbols.SymbolsAsync(document, cancellation);
        var classes = new List<CodeSymbol>();
        foreach (var symbol in outline)
            if (symbol.Kind == CodeSymbolKind.Class) classes.Add(symbol);

        var found = new List<CodeLocation>();
        if (kind == CodeDefinitionKind.Implementation)
        {
            // An override is implemented by every class that writes one.
            foreach (var type in classes)
                foreach (var member in type.Children)
                    if (member.Name == name && document.Line(member.Range.Start.Line).Contains(" override ", StringComparison.Ordinal))
                        found.Add(new CodeLocation(member.SelectionRange));
            return found;
        }
        if (kind == CodeDefinitionKind.TypeDefinition)
            return TypeOf(document, classes, name, position) is { } typed ? [typed] : [];

        // The member of the class the caret is in, then a class of that name, then the member in every class.
        foreach (var type in classes)
        {
            if (!Holds(type.Range, position)) continue;
            foreach (var member in type.Children)
                if (member.Name == name) return [new CodeLocation(member.SelectionRange)];
        }
        foreach (var type in classes)
            if (type.Name == name) found.Add(new CodeLocation(type.SelectionRange));
        if (found.Count > 0) return found;
        foreach (var type in classes)
            foreach (var member in type.Children)
                if (member.Name == name) found.Add(new CodeLocation(member.SelectionRange));
        if (found.Count > 0) return found;
        return Array.IndexOf(Framework, name) >= 0 ? [InFramework(name)] : [];
    }

    public Task<IReadOnlyList<CodeLocation>> ReferencesAsync(CodeDocument document, CodePosition position,
        CancellationToken cancellation)
    {
        if (NameAt(document, position) is not { } name) return Task.FromResult<IReadOnlyList<CodeLocation>>([]);
        var found = new List<CodeLocation>();
        foreach (var place in Uses(document, name, null)) found.Add(new CodeLocation(place));
        return Task.FromResult<IReadOnlyList<CodeLocation>>(found);
    }

    /// <summary>The places of the name at the caret, the ones that write it apart: where it is declared, and before an
    /// assignment. Null for a name the file does not declare, which leaves it to the words of the text.</summary>
    public async Task<IReadOnlyList<CodeOccurrence>?> OccurrencesAsync(CodeDocument document, CodePosition position,
        CancellationToken cancellation)
    {
        if (NameAt(document, position) is not { } name) return null;
        if (await ScopeOf(document, name, position, cancellation) is not { } scope) return null;
        var found = new List<CodeOccurrence>();
        foreach (var place in Uses(document, name, scope.Within))
        {
            var after = document.Line(place.End.Line).Substring(place.End.Column);
            var written = scope.Declared.Contains(place) || after.StartsWith(" = ", StringComparison.Ordinal);
            found.Add(new CodeOccurrence(place, written ? CodeOccurrenceKind.Write : CodeOccurrenceKind.Read));
        }
        return found;
    }

    public async Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation)
    {
        if (NameAt(document, position) is not { } name) return null;
        return await ScopeOf(document, name, position, cancellation) is null
            ? CodeRenameTarget.Refused($"{name} is not declared in this file, so it cannot be renamed here.")
            : new CodeRenameTarget(document.WordAt(position));
    }

    public async Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
        CancellationToken cancellation)
    {
        if (NameAt(document, position) is not { } name) return null;
        if (await ScopeOf(document, name, position, cancellation) is not { } scope) return null;
        foreach (var c in newName)
            if (!CodeDocument.IsWordChar(c)) return CodeRenameEdits.Refused($"{newName} is not a name.");
        if (char.IsAsciiDigit(newName[0])) return CodeRenameEdits.Refused($"{newName} is not a name.");
        var edits = new List<CodeTextEdit>();
        foreach (var place in Uses(document, name, scope.Within)) edits.Add(new CodeTextEdit(place, newName));
        return CodeRenameEdits.Here(edits);
    }

    /// <summary>What a name of the file reaches: the whole file when it is a class, the class the caret is in when it is
    /// one of its members, and where it is declared there.</summary>
    private sealed record Scope(CodeRange? Within, IReadOnlyList<CodeRange> Declared);

    /// <summary>What <paramref name="name"/> reaches from <paramref name="position"/>, or null when the file does not
    /// declare it.</summary>
    private async Task<Scope?> ScopeOf(CodeDocument document, string name, CodePosition position, CancellationToken cancellation)
    {
        foreach (var type in await _symbols.SymbolsAsync(document, cancellation))
        {
            if (type.Kind != CodeSymbolKind.Class) continue;
            // A constructor has its class's name, and is written where the class is.
            var declared = new List<CodeRange>();
            foreach (var member in type.Children)
                if (member.Name == name) declared.Add(member.SelectionRange);
            if (type.Name == name)
            {
                declared.Add(type.SelectionRange);
                return new Scope(null, declared);
            }
            if (declared.Count > 0 && Holds(type.Range, position)) return new Scope(type.Range, declared);
        }
        return null;
    }

    /// <summary>Every place <paramref name="name"/> stands as a whole word, in the whole file or
    /// <paramref name="within"/> a stretch of it.</summary>
    private static List<CodeRange> Uses(CodeDocument document, string name, CodeRange? within)
    {
        var found = new List<CodeRange>();
        for (var line = 0; line < document.LineCount; line++)
        {
            var text = document.Line(line);
            var at = text.IndexOf(name, StringComparison.Ordinal);
            while (at >= 0)
            {
                var whole = (at == 0 || !CodeDocument.IsWordChar(text[at - 1]))
                    && (at + name.Length == text.Length || !CodeDocument.IsWordChar(text[at + name.Length]));
                var place = new CodeRange(new CodePosition(line, at), new CodePosition(line, at + name.Length));
                if (whole && (within is not { } stretch || Holds(stretch, place.Start))) found.Add(place);
                at = text.IndexOf(name, at + name.Length, StringComparison.Ordinal);
            }
        }
        return found;
    }

    /// <summary>The type of the member named <paramref name="name"/>, by the word its declaration writes before the
    /// name: a class of the file, or one of the framework's.</summary>
    private static CodeLocation? TypeOf(CodeDocument document, List<CodeSymbol> classes, string name, CodePosition position)
    {
        foreach (var type in classes)
        {
            if (!Holds(type.Range, position)) continue;
            foreach (var member in type.Children)
            {
                if (member.Name != name || member.Kind == CodeSymbolKind.Constructor) continue;
                var line = document.Line(member.SelectionRange.Start.Line);
                var before = line.Substring(0, member.SelectionRange.Start.Column).TrimEnd();
                var typeName = before.Substring(before.LastIndexOf(' ') + 1);
                var generic = typeName.IndexOf('<');
                if (generic > 0) typeName = typeName.Substring(0, generic);
                foreach (var declared in classes)
                    if (declared.Name == typeName) return new CodeLocation(declared.SelectionRange);
                return InFramework(typeName);
            }
        }
        return null;
    }

    /// <summary>Where the framework defines <paramref name="name"/>: its own source, another document.</summary>
    private static CodeLocation InFramework(string name) =>
        new(new CodeRange(new CodePosition(0, 0))) { Document = "System/" + char.ToUpperInvariant(name[0]) + name.Substring(1) + ".cs" };

    /// <summary>The word at <paramref name="position"/>, on the character there or the one before it.</summary>
    private static string? NameAt(CodeDocument document, CodePosition position)
    {
        var line = document.Line(position.Line);
        var column = position.Column < line.Length && CodeDocument.IsWordChar(line[position.Column]) ? position.Column
            : position.Column > 0 && position.Column - 1 < line.Length && CodeDocument.IsWordChar(line[position.Column - 1]) ? position.Column - 1
            : -1;
        if (column < 0) return null;
        var word = document.WordAt(new CodePosition(position.Line, column));
        return document.TextIn(word);
    }

    private static bool Holds(CodeRange range, CodePosition position) =>
        range.Start.CompareTo(position) <= 0 && position.CompareTo(range.End) <= 0;
}
