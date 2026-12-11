using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The fixture workbook as Excel saved it (#989, task 1.15): <c>tests/Fixtures/formulas.xlsx</c>, the source workbook
/// <see cref="FormulaFixtureSource"/> writes, opened and saved by Excel for the web in English (United States). It is read
/// for three things: the application that saved it, and for each row of the cases' sheet the case's id (column A) and the
/// value Excel computed for its formula (column B), from the formula cell's cached <c>&lt;v&gt;</c> and its type. Read with
/// <see cref="ZipArchive"/> and LINQ to XML alone, as the source is written.
/// </summary>
internal sealed class FormulaExcelWorkbook
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Properties = "http://schemas.openxmlformats.org/officeDocument/2006/extended-properties";

    private FormulaExcelWorkbook(string application, IReadOnlyDictionary<int, (string Id, string Formula, SheetValue Value)> rows)
    {
        Application = application;
        Rows = rows;
    }

    /// <summary>The application <c>docProps/app.xml</c> names: who saved the workbook.</summary>
    public string Application { get; }

    /// <summary>Each row of the cases' sheet that holds a formula in column B: the case's id, the formula as Excel kept it
    /// and the value Excel computed for it.</summary>
    public IReadOnlyDictionary<int, (string Id, string Formula, SheetValue Value)> Rows { get; }

    /// <summary>The path of the saved fixture, found above the test's output folder.</summary>
    public static string Path
    {
        get
        {
            var here = new DirectoryInfo(AppContext.BaseDirectory);
            while (here is not null && !File.Exists(System.IO.Path.Combine(here.FullName, "tests", "Fixtures", "formulas.xlsx")))
                here = here.Parent;
            if (here is null) throw new FileNotFoundException("tests/Fixtures/formulas.xlsx is not above " + AppContext.BaseDirectory);
            return System.IO.Path.Combine(here.FullName, "tests", "Fixtures", "formulas.xlsx");
        }
    }

    public static FormulaExcelWorkbook Load()
    {
        using var archive = ZipFile.OpenRead(Path);
        var application = Part(archive, "docProps/app.xml").Root!.Element(Properties + "Application")?.Value ?? "";
        var shared = archive.GetEntry("xl/sharedStrings.xml") is null
            ? new List<string>()
            : Part(archive, "xl/sharedStrings.xml").Root!.Elements(Main + "si")
                .Select(item => string.Concat(item.Descendants(Main + "t").Select(text => text.Value))).ToList();
        var rows = new Dictionary<int, (string, string, SheetValue)>();
        foreach (var row in Part(archive, "xl/worksheets/sheet1.xml").Descendants(Main + "row"))
        {
            var number = int.Parse(row.Attribute("r")!.Value, CultureInfo.InvariantCulture);
            var cells = row.Elements(Main + "c").ToDictionary(cell => Column(cell.Attribute("r")!.Value));
            if (!cells.TryGetValue("B", out var formula) || formula.Element(Main + "f") is not { } f) continue;
            var id = cells.TryGetValue("A", out var a) ? Text(a, shared) : "";
            rows[number] = (id, f.Value, Value(formula, shared));
        }
        return new FormulaExcelWorkbook(application, rows);
    }

    private static XDocument Part(ZipArchive archive, string name)
    {
        using var stream = archive.GetEntry(name)!.Open();
        return XDocument.Load(stream);
    }

    private static string Column(string reference) => new(reference.TakeWhile(char.IsLetter).ToArray());

    private static string Text(XElement cell, List<string> shared)
    {
        var type = cell.Attribute("t")?.Value;
        if (type == "inlineStr") return string.Concat(cell.Descendants(Main + "t").Select(text => text.Value));
        var raw = cell.Element(Main + "v")?.Value ?? "";
        return type == "s" ? shared[int.Parse(raw, CultureInfo.InvariantCulture)] : raw;
    }

    /// <summary>The value Excel cached for a formula cell, read by the cell's type: a number when it has none, text for
    /// <c>str</c> (an empty one when Excel wrote no value), a boolean for <c>b</c> and an error for <c>e</c>.</summary>
    private static SheetValue Value(XElement cell, List<string> shared)
    {
        var raw = cell.Element(Main + "v")?.Value ?? "";
        return cell.Attribute("t")?.Value switch
        {
            "str" or "inlineStr" => SheetValue.FromText(Text(cell, shared)),
            "s" => SheetValue.FromText(shared[int.Parse(raw, CultureInfo.InvariantCulture)]),
            "b" => SheetValue.FromBoolean(raw == "1"),
            "e" => SheetValue.FromError(SheetValue.ErrorOf(raw)),
            _ => raw.Length == 0 ? SheetValue.Empty : SheetValue.FromNumber(double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture)),
        };
    }
}
