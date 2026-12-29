namespace eQuantic.UI.Code;

/// <summary>
/// A word a program closes a string with, as the number that goes from line to line in a language's state: C++'s
/// <c>R"sql(…)sql"</c>, a here-document's <c>EOT</c>.
/// <para>
/// A number made FROM the word, and not one given to it. A table of the words seen would belong to a language, which is one
/// object for every document a process ever opens, and would keep each word anyone typed.
/// </para>
/// </summary>
internal static class CodeDelimiter
{
    private const int Most = 0x0FFFFFFF;

    /// <summary>The key of <paramref name="word"/>: 0 for none, and never negative. Two words of one key would close each
    /// other's strings, and one in 268 million pairs has one.</summary>
    internal static int KeyOf(string word)
    {
        var key = 0;
        foreach (var c in word) key = (key * 31 + c) & Most;
        return key;
    }
}
