namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The functions a calculator knows (#989), an immutable registry an app adds to: <see cref="With"/> answers a catalog
/// with one function more and refuses a name already there, so an app never replaces <c>SUM</c> by accident, and
/// <see cref="Without"/> is for the one that means to. A name is found in any case.
/// </summary>
public sealed class FormulaCatalog
{
    private readonly Dictionary<string, FormulaFunction> _functions;

    private FormulaCatalog(Dictionary<string, FormulaFunction> functions) => _functions = functions;

    /// <summary>A catalog that holds no function.</summary>
    public static FormulaCatalog Empty { get; } = new(new Dictionary<string, FormulaFunction>());

    /// <summary>
    /// The functions the engine ships (#989): the first tier of the spec, the math, statistics, logic, text and
    /// information functions whose answer Excel decides alone, and the later tiers as they are written. An app adds its
    /// own with <see cref="With"/>; this catalogue is immutable, so no app changes what another sees.
    /// </summary>
    public static FormulaCatalog Standard { get; } = Of([
        .. FormulaTierOne.Functions(),
        .. FormulaTierTwo.Functions(),
        .. FormulaTierTwoText.Functions(),
        .. FormulaTierThree.Functions(),
        .. FormulaTierFour.Functions(),
    ]);

    /// <summary>The functions, in the order they were added.</summary>
    public IReadOnlyCollection<FormulaFunction> Functions => _functions.Values;

    private static FormulaCatalog Of(List<FormulaFunction> functions)
    {
        var catalog = Empty;
        foreach (var function in functions) catalog = catalog.With(function);
        return catalog;
    }

    /// <summary>The function called <paramref name="name"/>, in any case; null when the catalog holds none.</summary>
    public FormulaFunction? Find(string name) =>
        _functions.TryGetValue(name.ToUpperInvariant(), out var function) ? function : null;

    /// <summary>This catalog and <paramref name="function"/>. A name the catalog already holds is refused with an
    /// <see cref="ArgumentException"/> that names it.</summary>
    public FormulaCatalog With(FormulaFunction function)
    {
        if (!Callable(function.Name))
            throw new ArgumentException("A formula cannot call a function named '" + function.Name
                + "': a name starts with a letter or an underscore and holds letters, digits, underscores and points.");
        var key = function.Name.ToUpperInvariant();
        if (_functions.ContainsKey(key))
            throw new ArgumentException("The catalog already holds a function named " + key + ".");
        var functions = new Dictionary<string, FormulaFunction>(_functions);
        functions[key] = function;
        return new FormulaCatalog(functions);
    }

    /// <summary>Whether the grammar reads <paramref name="name"/> as a name it can call: a letter or an underscore, then
    /// letters, digits, underscores and points (<c>FormulaTokenizer</c>), so no function registers that no formula reaches.</summary>
    private static bool Callable(string name)
    {
        if (name.Length == 0 || !(char.IsLetter(name[0]) || name[0] == '_')) return false;
        foreach (var c in name)
            if (!(char.IsLetterOrDigit(c) || c == '_' || c == '.')) return false;
        return true;
    }

    /// <summary>This catalog without the function called <paramref name="name"/>.</summary>
    public FormulaCatalog Without(string name)
    {
        var functions = new Dictionary<string, FormulaFunction>(_functions);
        functions.Remove(name.ToUpperInvariant());
        return new FormulaCatalog(functions);
    }
}
