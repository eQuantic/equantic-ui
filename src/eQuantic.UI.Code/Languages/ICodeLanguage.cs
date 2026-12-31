using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// A LANGUAGE, as far as colouring is concerned: it reads one line at a time and hands back the
/// spans, carrying a state of its own across the line break.
/// <para>
/// Line-at-a-time with carry-over state is the shape every real editor uses, and the reason is
/// incremental re-colouring: when line 40 changes, only line 40 re-tokenizes — and its successors
/// only if the carried state came out different. A block comment opened on line 40 is exactly that
/// case, and it is why the state exists at all.
/// </para>
/// </summary>
[NotAService]
public interface ICodeLanguage
{
    /// <summary>What this language is called, for a picker or a caption.</summary>
    string Name { get; }

    /// <summary>
    /// Appends the tokens of <paramref name="line"/> to <paramref name="into"/> and returns the
    /// state the NEXT line starts in. <paramref name="state"/> is <see cref="CodeState.Start"/> at the top of
    /// a document and otherwise whatever this method last returned — the meaning of its number belongs to the
    /// language. A line that ends inside another language says so in it (<see cref="CodeState.Inside"/>), and the
    /// editor's commands follow that language there.
    /// </summary>
    CodeState Tokenize(string line, CodeState state, List<CodeToken> into);

    /// <summary>
    /// How this language COMMENTS, INDENTS and PAIRS — everything the editor's behaviours are
    /// built from. Defaulted, so a language that only wants colours writes nothing.
    /// </summary>
    CodeLanguageRules Rules => CodeLanguageRules.Default;

    /// <summary>
    /// The words the language itself owns (its reserved words, its built-in types, its constants),
    /// which a completion offers wherever a word starts (<see cref="CodeKeywordCompletionProvider"/>).
    /// One list, read by the colours and the completion alike where a language keeps both. None by
    /// default.
    /// </summary>
    IReadOnlyList<string> Keywords => [];

    /// <summary>What a document of this language folds by when the app gives the editor no provider, or null, the default, for
    /// its indentation.</summary>
    ICodeFoldProvider? Folds => null;

    /// <summary>Whether a new line after <paramref name="before"/>, a line up to the caret, is one step deeper: it ends, white
    /// space aside, with one of <see cref="CodeLanguageRules.IndentAfter"/> unless the language says otherwise.
    /// <paramref name="state"/> is the one the line starts in.</summary>
    bool OpensBlock(string before, CodeState state)
    {
        var text = before.TrimEnd();
        return text.Length > 0 && Rules.IndentAfter.Contains(text[^1]);
    }

    /// <summary>Whether <paramref name="after"/>, a line from its first character that is no space, starts with what closes a
    /// block: one of <see cref="CodeLanguageRules.OutdentOn"/> unless the language says otherwise. A mark steps its line back as it
    /// is typed, and a word, <c>end</c>, when Enter leaves it, since it may be the start of another until then.</summary>
    bool ClosesBlock(string after) => after.Length > 0 && Rules.OutdentOn.Contains(after[0]);

    /// <summary>Whether a new line after <paramref name="before"/>, a line up to the caret, is one step back: the line ends the block
    /// it is in, as <c>;;</c> does in a shell. <paramref name="state"/> is the one the line starts in. None does by default.</summary>
    bool EndsBlock(string before, CodeState state) => false;

    /// <summary>How many of the blocks that <paramref name="closing"/> closes, a line that starts with a word that does
    /// (<see cref="ClosesBlock"/>), <paramref name="line"/> opens and leaves open, or, below 0, how many it ends. Enter looks up the
    /// document with it for the line a closing word stands under. None by default.</summary>
    int BlocksOf(string line, string closing) => 0;

    /// <summary>What a new line after <paramref name="before"/>, a line up to the caret, starts with past its indentation: the next
    /// mark of a list. Nothing by default, and null where the line holds a mark and nothing after it, which the new line takes off
    /// in the place of going on.</summary>
    string? Continues(string before) => "";
}
