using System.Globalization;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The words and the punctuation a formula is written in (#989): the decimal separator, the separator between a call's
/// arguments, the words for true and false and the functions' names. A cell holds a formula in Excel's own form
/// (<see cref="Excel"/>), and the person types and reads it in the culture's, which the calculator builds when it reads or
/// shows an entry.
/// </summary>
/// <remarks>
/// A built-in function has a name in each language (#2213), and a stored name always wins over it. Shown, a function is
/// written by its local name, unless the catalogue stores another under that name. Typed, a name is the function stored
/// under it, or else the one whose local name it is, or else itself, as typed. Both rules give a stored name to its owner,
/// so what is shown is always read back as the same function, and an app's own <c>SOMA</c> is <c>SOMA</c> everywhere. A
/// stored name no function has is <c>#NAME?</c> and is shown as it is stored, and committing it again reads it as if it had
/// just been typed: a <c>SOMA</c> a file brought in is the sum in Portuguese from then on, which is how Excel mends one. An
/// English name typed in any language is read, where Excel answers <c>#NAME?</c>: a formula pasted from a page works.
/// The separators are the culture's and the names the interface language's, the split .NET makes and Excel too: a German
/// Excel on a Swiss system writes <c>=SUMME(1.5;2)</c>.
/// </remarks>
internal sealed class FormulaDialect
{
    /// <summary>The functions whose names this dialect writes in the interface's language; null for Excel's own form.</summary>
    private readonly FormulaCatalog? _catalog;

    /// <summary>The stored name of each function, by the name it is shown under, built when a typed name asks for it.</summary>
    private Dictionary<string, string>? _stored;

    public FormulaDialect(string decimalSeparator, string listSeparator, string trueWord, string falseWord,
        FormulaCatalog? catalog = null)
    {
        DecimalSeparator = decimalSeparator;
        ListSeparator = listSeparator;
        TrueWord = trueWord;
        FalseWord = falseWord;
        _catalog = catalog;
    }

    /// <summary>Excel's own form, the one a cell stores and OOXML writes: <c>.</c>, <c>,</c>, TRUE, FALSE and the English
    /// names.</summary>
    public static FormulaDialect Excel { get; } = new(".", ",", "TRUE", "FALSE");

    /// <summary>The form the person types in and reads: the page's culture's decimal separator and list separator, read
    /// now, the words for true and false the sheet's <paramref name="words"/> read, written in capitals as Excel writes
    /// them, and the names of the functions of <paramref name="catalog"/> in the interface's language. A culture whose list
    /// separator IS its decimal separator (.NET's en-PT writes a comma for both) separates arguments with a semicolon, as
    /// Excel does where the two would collide: <c>=SUM(1,5;2)</c>, never an ambiguous <c>=SUM(1,5,2)</c>.</summary>
    public static FormulaDialect OfTheCulture(SheetValueReader words, FormulaCatalog catalog)
    {
        var decimalSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        var listSeparator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
        if (listSeparator == decimalSeparator) listSeparator = ";";
        return new(decimalSeparator, listSeparator, words.TrueWord.ToUpperInvariant(), words.FalseWord.ToUpperInvariant(), catalog);
    }

    public string DecimalSeparator { get; }

    public string ListSeparator { get; }

    public string TrueWord { get; }

    public string FalseWord { get; }

    /// <summary>The name <paramref name="function"/> is shown under: its local one, unless another function of the catalogue
    /// is stored under it.</summary>
    public string NameOf(FormulaFunction function)
    {
        var own = function.Name.ToUpperInvariant();
        if (_catalog is null || function.LocalName is not { } localName) return own;
        var local = localName().ToUpperInvariant();
        return _catalog.Find(local) is { } owner && owner.Name.ToUpperInvariant() != own ? own : local;
    }

    /// <summary>A stored call's name as this dialect shows it; one the catalogue does not hold is shown as it is stored.</summary>
    public string Shown(string stored) => _catalog?.Find(stored) is { } function ? NameOf(function) : stored;

    /// <summary>The name a cell stores for the one <paramref name="typed"/> before a parenthesis, in any case; a name nothing
    /// knows is stored as typed, in capitals.</summary>
    public string Stored(string typed)
    {
        var name = typed.ToUpperInvariant();
        if (_catalog is null || _catalog.Find(name) is not null) return name;
        _stored ??= ByShownName(_catalog);
        return _stored.TryGetValue(name, out var stored) ? stored : name;
    }

    /// <summary>The boolean a <paramref name="word"/> without parentheses is, or null when it is none: the sheet's word, the
    /// English one, or the name of the function <c>TRUE</c> or <c>FALSE</c> in the interface's language.</summary>
    public bool? Truth(string word)
    {
        if (string.Equals(word, TrueWord, StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(word, FalseWord, StringComparison.OrdinalIgnoreCase)) return false;
        switch (Stored(word))
        {
            case "TRUE": return true;
            case "FALSE": return false;
            default: return null;
        }
    }

    private Dictionary<string, string> ByShownName(FormulaCatalog catalog)
    {
        var names = new Dictionary<string, string>();
        foreach (var function in catalog.Functions) names[NameOf(function)] = function.Name.ToUpperInvariant();
        return names;
    }
}
