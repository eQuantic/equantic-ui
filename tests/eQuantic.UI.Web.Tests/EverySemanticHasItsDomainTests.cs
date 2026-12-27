using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every one of the .NET semantics eqc can write (<see cref="Eq"/>) is exported by one domain of the runtime
/// (<c>semantics/&lt;domain&gt;.ts</c>, #3046). The module eqc writes imports the name it calls, so one no domain exports
/// is a build no app can make, and one two domains export is two entries of the set for one function.
/// </summary>
public class EverySemanticHasItsDomainTests
{
    private static readonly string Domains = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src", "semantics");

    /// <summary>What every name of a semantic starts with, <c>$eq$&lt;domain&gt;$&lt;name&gt;</c>.</summary>
    private const string Prefix = "$eq$";

    private static readonly Regex Named = new(@"(?<=[\s{,])\$eq\$[\w$]+(?=[\s,}])", RegexOptions.CultureInvariant);

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    /// <summary>What each domain exports, from its own text.</summary>
    private static Dictionary<string, List<string>> Exported() =>
        Directory.GetFiles(Domains, "*.ts").Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal))
            .ToDictionary(file => Path.GetFileNameWithoutExtension(file), file => Named.Matches(File.ReadAllText(file)).Select(match => match.Value).ToList());

    private static List<string> Written() =>
        typeof(Eq).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name != Prefix).ToList();

    [Fact]
    public void EveryNameEqcWrites_IsExportedByADomain()
    {
        var exported = Exported().Values.SelectMany(names => names).ToHashSet(StringComparer.Ordinal);
        var written = Written();
        written.Should().HaveCountGreaterThan(250, "the names are read from Eq's own constants");

        // A constant that ends in the separator is the start of a family's names (`$eq$guard$`), which its strategy completes.
        written.Where(name => name.EndsWith('$') ? !exported.Any(known => known.StartsWith(name, StringComparison.Ordinal)) : !exported.Contains(name))
            .Should().BeEmpty("a module imports the name it calls, and no domain exports these");
    }

    [Fact]
    public void NoNameIsExportedByTwoDomains() =>
        Exported().SelectMany(domain => domain.Value.Select(name => (Name: name, Domain: domain.Key)))
            .GroupBy(export => export.Name).Where(group => group.Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(export => export.Domain))}")
            .Should().BeEmpty("one function of the runtime is in one entry of its set");
}
