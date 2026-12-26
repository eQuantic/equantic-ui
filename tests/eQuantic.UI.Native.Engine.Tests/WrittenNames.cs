using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>What the catalog tests share: a file of an unusual name on disk, the members a generated class
/// holds as Roslyn reads it, and the one line a build says of a file it left out.</summary>
internal static class WrittenNames
{
    /// <summary>Writes <paramref name="name"/> under <paramref name="folder"/>, or skips the test where the file
    /// system takes no such name.</summary>
    public static string OnDisk(string folder, string name, byte[] bytes)
    {
        Skip.If(OperatingSystem.IsWindows() && name.Any(c => char.IsControl(c) || c is '<' or '>' or '\\'),
            "the file system takes no such name");
        var path = Path.Combine(folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    /// <summary>The names of the members of <paramref name="type"/> in <paramref name="code"/>, which parses
    /// clean and declares that class and nothing else.</summary>
    public static IReadOnlyList<string> MembersOf(string code, string type)
    {
        var tree = CSharpSyntaxTree.ParseText(code, new CSharpParseOptions(LanguageVersion.Preview));
        tree.GetDiagnostics().Should().BeEmpty("the catalog is compiled with the app");
        var declared = tree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>().ToList();
        declared.Select(one => one.Identifier.ValueText).Should().Equal(type);
        return ((TypeDeclarationSyntax)declared[0]).Members.Select(member => member switch
        {
            FieldDeclarationSyntax field => string.Join(",", field.Declaration.Variables.Select(one => one.Identifier.ValueText)),
            PropertyDeclarationSyntax property => property.Identifier.ValueText,
            _ => member.Kind().ToString(),
        }).ToList();
    }

    /// <summary>One line was said, and it holds nothing that ends one.</summary>
    public static void OneLine(StringWriter log)
    {
        var lines = log.ToString().ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        lines.Should().ContainSingle();
        lines[0].Should().NotBeEmpty().And.Match(line => !line.Any(c => char.IsControl(c) || c == '\u2028' || c == '\u2029'));
    }
}
