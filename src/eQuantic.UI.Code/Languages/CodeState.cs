namespace eQuantic.UI.Code;

/// <summary>
/// What a line hands the next one: a number that belongs to its language, and what is held around it. A language that needs the number
/// alone answers one, which converts, and nothing is made for it.
/// <para>
/// Two are equal when everything in them is, which is how <see cref="CodeHighlighter"/> knows where to stop reading after an edit. So
/// what a line leaves open is here, and nowhere else.
/// </para>
/// </summary>
/// <param name="Value">What the language itself keeps. 0 is the state a document starts in.</param>
public sealed record CodeState(int Value)
{
    private static readonly List<CodeState> Small = Enumerable.Range(0, 32).Select(value => new CodeState(value)).ToList();

    /// <summary>The state a document starts in.</summary>
    public static CodeState Start => Small[0];

    /// <summary>The brackets open in the expression the line ended in (<see cref="Around"/>), the outermost first.</summary>
    public string Open { get; init; } = "";

    /// <summary>The string whose expression the line ended in, as it was before the expression, or null out of any:
    /// <c>`…${</c>.</summary>
    public CodeState? Around { get; init; }

    /// <summary>The language the next line goes on in, where this one holds another: the script of a page, the fence of a README.
    /// Null while it goes on in this one.</summary>
    public ICodeLanguage? Inside { get; init; }

    /// <summary>The state of the language held. A page of PHP keeps the page's here while the code is read, for when it comes
    /// back.</summary>
    public CodeState? Inner { get; init; }

    /// <summary>The innermost language held, or null when none is.</summary>
    internal ICodeLanguage? Innermost
    {
        get
        {
            if (Inside is null) return null;
            var held = Inside;
            var state = Inner;
            while (state is not null && state.Inside is { } deeper)
            {
                held = deeper;
                state = state.Inner;
            }
            return held;
        }
    }

    public static implicit operator CodeState(int value) => value >= 0 && value < 32 ? Small[value] : new CodeState(value);
}
