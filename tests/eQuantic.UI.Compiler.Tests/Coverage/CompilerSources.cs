using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Tests.Coverage;

/// <summary>The compiler's own sources, parsed, as the guards that read them ask.</summary>
internal static class CompilerSources
{
    /// <summary>Each file the compiler is built from, by its path in the repository.</summary>
    public static IEnumerable<(string File, SyntaxTree Tree)> Trees()
    {
        var root = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Compiler");
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        // …and the files its project links from beside it (`src/Shared`), which compile into it as well.
        var linked = System.Xml.Linq.XDocument.Load(Path.Combine(root, "eQuantic.UI.Compiler.csproj"))
            .Descendants("Compile")
            .Select(item => (string?)item.Attribute("Include"))
            .OfType<string>()
            .Select(include => Path.GetFullPath(Path.Combine(root, include)));
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Concat(linked)
            .Select(file => (Relative(file), CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, path: file)));
    }

    private static string Relative(string file) =>
        Path.GetRelativePath(RepoRoot(), file).Replace(Path.DirectorySeparatorChar, '/');

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
