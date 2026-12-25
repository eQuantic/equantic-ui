namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// <c>tests/Fixtures/formulas.fixture.tsv</c> read (#989): the formulas the engine is pinned against Excel on, one per
/// line, their inputs and a note. The columns are in the file's own header.
/// </summary>
internal sealed class FormulaFixtureTable
{
    /// <summary>The row of the workbook the first case is written into: a header row stands above it.</summary>
    public const int FirstRow = 2;

    private FormulaFixtureTable(IReadOnlyList<FormulaFixtureCase> cases) => Cases = cases;

    public IReadOnlyList<FormulaFixtureCase> Cases { get; }

    /// <summary>The fixture of this repository, found from where the tests run.</summary>
    public static FormulaFixtureTable Load()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !File.Exists(Path.Combine(here.FullName, "tests", "Fixtures", "formulas.fixture.tsv")))
            here = here.Parent;
        if (here is null) throw new FileNotFoundException("tests/Fixtures/formulas.fixture.tsv is not above " + AppContext.BaseDirectory);
        return Read(File.ReadAllLines(Path.Combine(here.FullName, "tests", "Fixtures", "formulas.fixture.tsv")));
    }

    /// <summary>The cases of a fixture's lines; a comment and a blank line are none, and a line that is no case is refused
    /// with its number.</summary>
    public static FormulaFixtureTable Read(IEnumerable<string> lines)
    {
        var cases = new List<FormulaFixtureCase>();
        var number = 0;
        foreach (var line in lines)
        {
            number++;
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var columns = line.Split('\t');
            if (columns.Length != 4) throw new FormatException($"Line {number}: a case has four columns separated by a tab, this one has {columns.Length}.");
            if (columns[0].Length == 0 || !IsFormula(columns[1])) throw new FormatException($"Line {number}: a case has an id and a formula that starts with =, or an array one between braces, {{=…}}.");
            var inputs = columns[2].Length == 0
                ? new List<FormulaFixtureInput>()
                : columns[2].Split('|').Select(FormulaFixtureInput.Read).ToList();
            cases.Add(new FormulaFixtureCase(columns[0], columns[1], inputs, columns[3], FirstRow + cases.Count));
        }
        return new FormulaFixtureTable(cases);
    }

    private static bool IsFormula(string text) =>
        text.StartsWith('=') || (text.StartsWith("{=", StringComparison.Ordinal) && text.EndsWith('}'));
}
