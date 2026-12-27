using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The twins of the SDK's own library are built in a compilation whose name is no SDK assembly's (#2998): a
/// <c>params</c> parameter a framework type declares there is a rest parameter, as every call site spreads into it.
/// </summary>
public class AParamsOfTheLibrarysTwinsTests
{
    private const string Source = """
        namespace eQuantic.UI.Components;

        public static class Spread
        {
            public static int Count(int first, params string[] rest) => first + rest.Length;

            public static int Two() => Count(0, "a", "b");
        }
        """;

    [Fact]
    public void TheDeclarationTakesTheElements_TheCallSiteSpreads()
    {
        var tree = CSharpSyntaxTree.ParseText(Source, ParseDefaults.Options, path: "Spread.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(file => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(file => (MetadataReference)TestReferences.Of(file));
        var compilation = RuntimeTwins.Compilation([tree, RuntimeTwins.ImplicitUsingsTree(ParseDefaults.Options)], references);
        var compiler = new ComponentCompiler { TypeAnnotations = true };
        compiler.SetProjectCompilation(compilation);

        var emitted = string.Join("\n", compiler.CompileSource(Source, "Spread.cs").Select(module => module.TypeScript));

        emitted.Should().Contain("...rest: string[]");
        emitted.Should().Contain("Spread$count(0, 'a', 'b')");
    }
}
