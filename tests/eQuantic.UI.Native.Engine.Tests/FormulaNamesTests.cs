using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The built-in functions' names in the culture's language (#2213): five resource files and their typed accessor hold one
/// set of keys, a key being the English name with its points written as underscores, and every name is one a formula can
/// call, unique in its language and no other function's English name, so a name shown is always read back as the same
/// function.
/// </summary>
public class FormulaNamesTests
{
    private static readonly string[] Files = ["", "pt-BR", "es", "fr", "de"];

    private static string SourceDirectory()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Sheet.Formulas")))
            here = here.Parent;
        if (here is null) throw new DirectoryNotFoundException("src/eQuantic.UI.Sheet.Formulas is not above " + AppContext.BaseDirectory);
        return Path.Combine(here.FullName, "src", "eQuantic.UI.Sheet.Formulas");
    }

    /// <summary>A file's keys and names, in its order, a key written twice kept twice.</summary>
    private static List<(string Key, string Name)> Read(string culture)
    {
        var file = culture.Length == 0 ? "FormulaNames.resx" : "FormulaNames." + culture + ".resx";
        return XDocument.Load(Path.Combine(SourceDirectory(), file)).Root!.Elements("data")
            .Select(data => ((string)data.Attribute("name")!, (string)data.Element("value")!))
            .ToList();
    }

    private static string KeyOf(string english) => english.Replace('.', '_');

    /// <summary>The English names of the four tiers: what the catalogue holds, and the later tiers' still to be written.</summary>
    private static HashSet<string> BuiltIns() =>
        FormulaCatalog.Standard.Functions.Select(function => function.Name)
            .Concat(FormulaFixtureSourceTests.LaterTiers).ToHashSet();

    private static List<PropertyInfo> Accessors() =>
        typeof(FormulaCatalog).Assembly.GetType("eQuantic.UI.Sheet.Formulas.FormulaNames", throwOnError: true)!
            .GetProperties(BindingFlags.Static | BindingFlags.NonPublic)
            .Where(property => property.PropertyType == typeof(string))
            .ToList();

    [Fact]
    public void TheFiveFiles_AndTheAccessor_HoldTheSameKeys_OneForEachBuiltIn()
    {
        var keys = BuiltIns().Select(KeyOf).ToList();

        keys.Should().HaveCount(113).And.OnlyHaveUniqueItems();
        foreach (var culture in Files)
        {
            var written = Read(culture).Select(entry => entry.Key).ToList();
            written.Should().OnlyHaveUniqueItems("a key is written once in '" + culture + "'");
            written.Should().BeEquivalentTo(keys, "'" + culture + "' names every built-in and nothing else");
        }
        Accessors().Select(property => property.Name).Should().BeEquivalentTo(keys, "the accessor holds one property a key");
    }

    [Fact]
    public void TheNeutralFile_HoldsTheEnglishNames_AndEachAccessorReadsItsOwnKey()
    {
        var neutral = Read("");
        neutral.Should().OnlyContain(entry => entry.Key == KeyOf(entry.Name), "a key is its English name, points as underscores");
        neutral.Select(entry => entry.Name).Should().BeEquivalentTo(BuiltIns());

        var names = neutral.ToDictionary(entry => entry.Key, entry => entry.Name);
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            foreach (var property in Accessors())
                property.GetValue(null).Should().Be(names[property.Name], property.Name + " reads its own key");
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    public void EveryName_IsOneAFormulaCanCall_AsItIsWritten()
    {
        foreach (var culture in Files)
        {
            foreach (var (key, name) in Read(culture))
            {
                name.Should().Be(name.ToUpperInvariant(), culture + " " + key + " is compared with a typed name upper-cased");
                var read = new FormulaParser("=" + name + "()", FormulaDialect.Excel).Parse();
                read.Root.Should().BeOfType<FormulaCall>(culture + " " + key + ": " + name + " is read as a call")
                    .Which.Name.Should().Be(name);
            }
        }
    }

    [Fact]
    public void EveryName_IsUniqueInItsLanguage_AndNeverAnotherFunctionsEnglishName()
    {
        var english = Read("").ToDictionary(entry => entry.Name, entry => entry.Key);
        foreach (var culture in Files)
        {
            var entries = Read(culture);
            entries.Select(entry => entry.Name).Should().OnlyHaveUniqueItems("two functions cannot be called alike in '" + culture + "'");
            foreach (var (key, name) in entries)
                if (english.TryGetValue(name, out var owner))
                    owner.Should().Be(key, culture + ": " + name + " is another function's English name");
        }
    }

    [Theory]
    [InlineData("pt-BR", "SOMA")]
    [InlineData("es-ES", "SUMA")]
    [InlineData("es-MX", "SUMA")]
    [InlineData("fr-FR", "SOMME")]
    [InlineData("de-DE", "SUMME")]
    [InlineData("de-CH", "SUMME")]
    [InlineData("pt-PT", "SUM")]
    [InlineData("en-US", "SUM")]
    [InlineData("ja-JP", "SUM")]
    public void TheBuiltAssembly_NamesSum_InTheInterfacesLanguage(string culture, string expected)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

            Accessors().Single(property => property.Name == "SUM").GetValue(null).Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
