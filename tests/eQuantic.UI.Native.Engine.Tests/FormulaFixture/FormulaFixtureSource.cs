using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Writes the fixture's source workbook (#989): an UNSAVED <c>.xlsx</c> whose first sheet holds each case on a row of its
/// own, its id in column A, its formula in column B and its inputs from column C on, and no cached value anywhere, so that
/// Excel computes every formula when it opens the file. Someone opens it in Excel for the web, set to English (United
/// States), and saves it: the saved file, committed as it came back, is the fixture, holding each formula beside the value
/// Excel computed for it. Our code never writes that file again; a new case is added to the table, this source is written
/// again, and the saving is repeated. Made of <see cref="ZipArchive"/> and <see cref="XmlWriter"/> alone: the engine's
/// test project takes no spreadsheet library for a file it writes once.
/// </summary>
internal sealed class FormulaFixtureSource
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRelationships = "http://schemas.openxmlformats.org/package/2006/relationships";

    /// <summary>The functions Excel 2010 and later stores under the prefix <c>_xlfn.</c> (ECMA-376, 18.17.7, the future
    /// functions): written without it, Excel reads an unknown name and answers <c>#NAME?</c>. Tier 1 holds two; the
    /// tiers that follow hold the statistics of 2010 (<c>STDEV.S</c>, <c>RANK.EQ</c>…), the logic and text of 2013 and 2019
    /// (<c>XOR</c>, <c>IFS</c>, <c>TEXTJOIN</c>…), <c>CEILING.MATH</c>, <c>DAYS</c> and the lookups of 2021.</summary>
    private static readonly string[] FutureFunctions =
    [
        "IFNA", "CONCAT",
        "MAXIFS", "MINIFS", "MODE.SNGL", "STDEV.S", "STDEV.P", "VAR.S", "VAR.P", "RANK.EQ", "IFS", "SWITCH", "XOR", "TEXTJOIN",
        "CEILING.MATH", "FLOOR.MATH", "DAYS", "XLOOKUP", "XMATCH",
    ];

    /// <summary>The first style of a date: a number shown as a short date, and as a date with its time.</summary>
    private const int DateStyle = 1;

    private const int DateTimeStyle = 2;

    private readonly FormulaFixtureTable _table;

    public FormulaFixtureSource(FormulaFixtureTable table) => _table = table;

    /// <summary>The column letters of a 1-based column: 1 is A, 27 is AA.</summary>
    public static string ColumnName(int column)
    {
        var name = "";
        for (; column > 0; column = (column - 1) / 26) name = (char)('A' + (column - 1) % 26) + name;
        return name;
    }

    /// <summary>A formula as the file stores it, without its <c>=</c>, a future function under its prefix.</summary>
    public static string Stored(string formula)
    {
        var text = new StringBuilder();
        var quoted = false;
        for (var i = 1; i < formula.Length; i++)
        {
            var c = formula[i];
            if (c == '"') quoted = !quoted;
            if (!quoted && char.IsLetter(c) && (i == 1 || !IsNamePart(formula[i - 1])))
            {
                var end = i;
                while (end < formula.Length && IsNamePart(formula[end])) end++;
                var name = formula[i..end];
                if (end < formula.Length && formula[end] == '(' && FutureFunctions.Contains(name.ToUpperInvariant())) text.Append("_xlfn.");
                text.Append(name);
                i = end - 1;
                continue;
            }
            text.Append(c);
        }
        return text.ToString();
    }

    private static bool IsNamePart(char c) => char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '$';

    /// <summary>Writes the workbook into <paramref name="destination"/>.</summary>
    public void Write(Stream destination)
    {
        using var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);
        Part(archive, "[Content_Types].xml", ContentTypes);
        Part(archive, "_rels/.rels", writer => Relations(writer, ("rId1", "officeDocument", "xl/workbook.xml")));
        Part(archive, "xl/workbook.xml", Workbook);
        Part(archive, "xl/_rels/workbook.xml.rels", writer => Relations(writer,
            ("rId1", "worksheet", "worksheets/sheet1.xml"), ("rId2", "worksheet", "worksheets/sheet2.xml"), ("rId3", "styles", "styles.xml")));
        Part(archive, "xl/styles.xml", Styles);
        Part(archive, "xl/worksheets/sheet1.xml", Cases);
        Part(archive, "xl/worksheets/sheet2.xml", ReadMe);
    }

    private static void Part(ZipArchive archive, string name, Action<XmlWriter> write)
    {
        // A fixed time, so the same table writes the same bytes.
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        entry.LastWriteTime = new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero);
        using var stream = entry.Open();
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false });
        writer.WriteStartDocument(true);
        write(writer);
        writer.WriteEndDocument();
    }

    private static void ContentTypes(XmlWriter writer)
    {
        const string types = "http://schemas.openxmlformats.org/package/2006/content-types";
        const string sheet = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
        writer.WriteStartElement("Types", types);
        Default(writer, "rels", "application/vnd.openxmlformats-package.relationships+xml");
        Default(writer, "xml", "application/xml");
        Override(writer, "/xl/workbook.xml", sheet + "sheet.main+xml");
        Override(writer, "/xl/worksheets/sheet1.xml", sheet + "worksheet+xml");
        Override(writer, "/xl/worksheets/sheet2.xml", sheet + "worksheet+xml");
        Override(writer, "/xl/styles.xml", sheet + "styles+xml");
        writer.WriteEndElement();
    }

    private static void Default(XmlWriter writer, string extension, string type)
    {
        writer.WriteStartElement("Default");
        writer.WriteAttributeString("Extension", extension);
        writer.WriteAttributeString("ContentType", type);
        writer.WriteEndElement();
    }

    private static void Override(XmlWriter writer, string part, string type)
    {
        writer.WriteStartElement("Override");
        writer.WriteAttributeString("PartName", part);
        writer.WriteAttributeString("ContentType", type);
        writer.WriteEndElement();
    }

    private static void Relations(XmlWriter writer, params (string Id, string Kind, string Target)[] relations)
    {
        writer.WriteStartElement("Relationships", PackageRelationships);
        foreach (var (id, kind, target) in relations)
        {
            writer.WriteStartElement("Relationship");
            writer.WriteAttributeString("Id", id);
            writer.WriteAttributeString("Type", Relationships + "/" + kind);
            writer.WriteAttributeString("Target", target);
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
    }

    private static void Workbook(XmlWriter writer)
    {
        writer.WriteStartElement("workbook", Main);
        writer.WriteAttributeString("xmlns", "r", null, Relationships);
        writer.WriteStartElement("sheets");
        Sheet(writer, "Cases", 1, "rId1");
        Sheet(writer, "Read me", 2, "rId2");
        writer.WriteEndElement();
        // Computed when it opens: the cells hold no value.
        writer.WriteStartElement("calcPr");
        writer.WriteAttributeString("calcId", "191029");
        writer.WriteAttributeString("fullCalcOnLoad", "1");
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void Sheet(XmlWriter writer, string name, int id, string relationship)
    {
        writer.WriteStartElement("sheet");
        writer.WriteAttributeString("name", name);
        writer.WriteAttributeString("sheetId", id.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("r", "id", Relationships, relationship);
        writer.WriteEndElement();
    }

    private static void Styles(XmlWriter writer)
    {
        writer.WriteStartElement("styleSheet", Main);
        writer.WriteRaw("<fonts count=\"1\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>");
        writer.WriteRaw("<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>");
        writer.WriteRaw("<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>");
        writer.WriteRaw("<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>");
        writer.WriteRaw("<cellXfs count=\"3\">"
            + "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>"
            + "<xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>"
            + "<xf numFmtId=\"22\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>"
            + "</cellXfs>");
        writer.WriteRaw("<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>");
        writer.WriteEndElement();
    }

    private void Cases(XmlWriter writer)
    {
        writer.WriteStartElement("worksheet", Main);
        writer.WriteStartElement("cols");
        Width(writer, 1, 30);
        Width(writer, 2, 52);
        Width(writer, 3, 16);
        writer.WriteEndElement();
        writer.WriteStartElement("sheetData");
        Row(writer, 1, () =>
        {
            Text(writer, "A1", "id");
            Text(writer, "B1", "formula under test");
            Text(writer, "C1", "inputs, from column C");
        });
        foreach (var fixture in _table.Cases)
        {
            Row(writer, fixture.Row, () =>
            {
                Text(writer, "A" + fixture.Row, fixture.Id);
                Formula(writer, "B" + fixture.Row, fixture.WrittenFormula, fixture.IsArray);
                for (var i = 0; i < fixture.Inputs.Count; i++) Input(writer, ColumnName(3 + i) + fixture.Row, fixture, i);
            });
        }
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void ReadMe(XmlWriter writer)
    {
        string[] lines =
        [
            "The source of the formula engine's fixture (formulas.fixture.tsv, eQuantic.UI #989).",
            "Open this file in Excel for the web with the language and region set to English (United States), let it calculate, and save it as .xlsx.",
            "Do not edit a cell, add a sheet or sort: the saved file is committed exactly as it comes back, and its formulas are read from it.",
            "Column A names each case, column B holds the formula under test, and column C onward holds the cells it reads.",
        ];
        writer.WriteStartElement("worksheet", Main);
        writer.WriteStartElement("cols");
        Width(writer, 1, 140);
        writer.WriteEndElement();
        writer.WriteStartElement("sheetData");
        for (var i = 0; i < lines.Length; i++)
            Row(writer, i + 1, () => Text(writer, "A" + (i + 1), lines[i]));
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void Width(XmlWriter writer, int column, int width)
    {
        writer.WriteStartElement("col");
        writer.WriteAttributeString("min", column.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("max", column.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("width", width.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("customWidth", "1");
        writer.WriteEndElement();
    }

    private static void Row(XmlWriter writer, int row, Action cells)
    {
        writer.WriteStartElement("row");
        writer.WriteAttributeString("r", row.ToString(CultureInfo.InvariantCulture));
        cells();
        writer.WriteEndElement();
    }

    private static void Text(XmlWriter writer, string reference, string text)
    {
        writer.WriteStartElement("c");
        writer.WriteAttributeString("r", reference);
        writer.WriteAttributeString("t", "inlineStr");
        writer.WriteStartElement("is");
        writer.WriteStartElement("t");
        writer.WriteAttributeString("xml", "space", null, "preserve");
        writer.WriteString(text);
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void Formula(XmlWriter writer, string reference, string formula, bool array = false)
    {
        writer.WriteStartElement("c");
        writer.WriteAttributeString("r", reference);
        writer.WriteStartElement("f");
        if (array)
        {
            writer.WriteAttributeString("t", "array");
            writer.WriteAttributeString("ref", reference);
        }
        writer.WriteString(Stored(formula));
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void Input(XmlWriter writer, string reference, FormulaFixtureCase fixture, int index)
    {
        var input = fixture.Inputs[index];
        switch (input.Kind)
        {
            case FormulaFixtureInputKind.Empty:
                return;
            case FormulaFixtureInputKind.Formula:
                Formula(writer, reference, fixture.WrittenInput(index));
                return;
            case FormulaFixtureInputKind.Text:
                Text(writer, reference, input.Text);
                return;
        }
        writer.WriteStartElement("c");
        writer.WriteAttributeString("r", reference);
        if (input.Kind == FormulaFixtureInputKind.Boolean) writer.WriteAttributeString("t", "b");
        if (input.Kind == FormulaFixtureInputKind.Error) writer.WriteAttributeString("t", "e");
        if (input.Kind == FormulaFixtureInputKind.Date)
            writer.WriteAttributeString("s", (input.HasTime ? DateTimeStyle : DateStyle).ToString(CultureInfo.InvariantCulture));
        writer.WriteElementString("v", input.Kind switch
        {
            FormulaFixtureInputKind.Boolean => input.Number.ToString("0", CultureInfo.InvariantCulture),
            FormulaFixtureInputKind.Error => input.Text,
            _ => input.Number.ToString("R", CultureInfo.InvariantCulture),
        });
        writer.WriteEndElement();
    }
}
