using eQuantic.UI.Compiler.Parser;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// Every module of a build is bound in the build's own compilation (#2729). Each file was parsed again to be
/// compiled, and its new tree took the place of the one the compilation held, which makes another compilation:
/// one a module, and more, each with symbols and answers of its own, so every module bound again every body the
/// modules before it had bound. A cold build of an app that reached 310 types of a package took ten seconds of
/// which six were that, and nothing it wrote was wrong, so no other test saw it.
/// <para>
/// What is held here is the count of the compilations a build makes beside its own, which no machine's load
/// moves, and that a file whose text is not the one the build read, an editor's buffer, is still bound as it is.
/// </para>
/// </summary>
public class ABuildBindsItsFilesOnceTests
{
    /// <summary>A build of an app over two projects: a cold one, one after a save, and a cold one again.</summary>
    [Theory]
    // The solution's folder, spelled with a step that goes nowhere: a build may be handed such a path, and
    // each of its files has one name all the same.
    [InlineData(null, true)]
    [InlineData("./apps", true)]
    [InlineData("./apps", false)]
    public void EveryModuleOfABuild_IsBoundInItsOwnCompilation(string? folder, bool handSources)
    {
        using var solution = SharedLibrary.Solution(folder);
        var cold = solution.Build(handSources: handSources);
        cold.Failed.Should().BeFalse(cold.Errors);
        cold.AppBuild.ReferencedTypesCompiled.Should().BeGreaterThan(0, "the page reaches types of the projects the app references");
        cold.AppBuild.CompilationsMade.Should().Be(0, "the build holds every file it compiles, as it compiles it");

        solution.Write("App", "Screens/Home.cs", SharedLibrary.Home.Replace("? \"two\"", "? \"zwei\""));
        var (warm, wasWarm) = solution.Rebuild(cold);

        wasWarm.Should().BeTrue("only the text of a file changed");
        warm.Module("Home").Should().Contain("zwei");
        warm.AppBuild.CompilationsMade.Should().Be(0, "the saved file's new tree is the one the kept compilation holds now");
    }

    private const string Page = "public record Page(string Name) { public string Title() => Texts.Title; }";
    private const string Texts = "public static class Texts { public const string Title = \"shop\"; }";

    /// <summary>The platform's assemblies, which a record and a string are bound to.</summary>
    private static readonly Lazy<MetadataReference[]> Platform = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is "System.Runtime.dll" or "System.Private.CoreLib.dll" or "System.Collections.dll")
            .Select(TestReferences.Of).ToArray());

    /// <summary>A parser over a project of <see cref="Page"/> and <see cref="Texts"/>, as a build's is.</summary>
    private static (ComponentParser Parser, SemanticModelProvider Provider, CSharpCompilation Compilation) Project()
    {
        var compilation = CSharpCompilation.Create("App",
            new[] { ("Page.cs", Page), ("Texts.cs", Texts) }.Select(file => CSharpSyntaxTree.ParseText(file.Item2, path: file.Item1)),
            Platform.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var provider = new SemanticModelProvider();
        provider.SetProjectCompilation(compilation);
        var parser = new ComponentParser();
        parser.SetSemanticModelProvider(provider);
        return (parser, provider, compilation);
    }

    /// <summary>The tree the module of the record the file declares is written from.</summary>
    private static SyntaxTree TreeOf(ComponentParser parser, string source, string path = "Page.cs") =>
        parser.ParseSource(source, path).Single().SyntaxTree!;

    [Fact]
    public void AFileAsTheBuildReadIt_IsTheBuildsOwnTree()
    {
        var (parser, provider, compilation) = Project();

        var tree = TreeOf(parser, Page);

        tree.Should().BeSameAs(compilation.SyntaxTrees[0]);
        provider.GetSemanticModel(tree).Compilation.Should().BeSameAs(compilation);
    }

    /// <summary>The design engine compiles what the editor shows, which is not what the project was read from.</summary>
    [Fact]
    public void AnEditorsBuffer_IsBoundAsItIs_AgainstTheProject()
    {
        var (parser, provider, compilation) = Project();
        var buffer = Page.Replace("Title()", "Heading()");

        var tree = TreeOf(parser, buffer);
        var model = provider.GetSemanticModel(tree);

        tree.ToString().Should().Be(buffer);
        model.Compilation.GetTypeByMetadataName("Page")!.GetMembers("Heading").Should().ContainSingle("the buffer took the file's place");
        model.Compilation.SyntaxTrees.Should().HaveCount(2, "and stands beside no other text of the same file");
        model.GetDiagnostics().Should().BeEmpty("the project's other files are in sight");
        compilation.GetTypeByMetadataName("Page")!.GetMembers("Title").Should().ContainSingle("the project's own is as it was");
    }

    /// <summary>The path a file is asked by is what a diagnostic and a source map say.</summary>
    [Fact]
    public void AFileAskedByAnotherSpellingOfItsPath_KeepsTheOneItWasAskedBy()
    {
        var (parser, provider, _) = Project();

        var tree = TreeOf(parser, Page, "./Page.cs");

        tree.FilePath.Should().Be("./Page.cs");
        provider.GetSemanticModel(tree).Compilation.SyntaxTrees.Should().HaveCount(2, "it is the same file");
    }

    /// <summary>The design engine hands a compilation again for each document opened and closed.</summary>
    [Fact]
    public void ACompilationHandedAgain_IsTheOneAFileIsBoundIn()
    {
        var (parser, provider, compilation) = Project();
        TreeOf(parser, Page);
        var edited = CSharpSyntaxTree.ParseText(Page.Replace("Title()", "Heading()"), path: "Page.cs");
        var after = compilation.ReplaceSyntaxTree(compilation.SyntaxTrees[0], edited);

        provider.SetProjectCompilation(after);

        TreeOf(parser, edited.ToString()).Should().BeSameAs(edited);
        provider.GetSemanticModel(edited).Compilation.Should().BeSameAs(after);
        TreeOf(parser, Page).Should().NotBeSameAs(compilation.SyntaxTrees[0], "that tree is of the compilation before");
    }
}
