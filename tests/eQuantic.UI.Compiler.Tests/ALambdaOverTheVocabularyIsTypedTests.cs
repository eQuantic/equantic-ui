using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A lambda's parameter of a class the runtime provides is annotated with its twin's name, which the module imports: a
/// transpiled component takes its constructor's parameters as <c>any</c>, so a lambda handed to one has nothing to infer
/// from, and the runtime's strict <c>tsc</c> refused it (TS7006, the closed field of a picker, #815).
/// </summary>
public sealed class ALambdaOverTheVocabularyIsTypedTests
{
    private static string Compile(string members)
    {
        var source = $$"""
            using System;
            using eQuantic.UI.Primitives;

            public static class Holder
            {
                {{members}}
            }
            """;
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options, path: "Holder.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(file => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(file => (MetadataReference)TestReferences.Of(file))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create("Holder", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var compiler = new ComponentCompiler { TypeAnnotations = true };
        compiler.SetProjectCompilation(compilation);
        return string.Join("\n", compiler.CompileSource(source, "Holder.cs")
            .Where(result => result.ComponentName.StartsWith("Holder", StringComparison.Ordinal))
            .Select(result => result.TypeScript));
    }

    [Theory]
    [InlineData("public static Func<VisualNode, VisualNode> Wrap() => surface => surface;", "(surface: VisualNode) =>")]
    [InlineData("public static Func<VisualNode?, int> Count() => node => node is null ? 0 : 1;", "(node: VisualNode | null) =>")]
    public void ItsParameterNamesTheTwin(string members, string head)
    {
        var module = Compile(members);

        module.Should().Contain(head);
        module.Should().MatchRegex(@"import \{[^}]*\bVisualNode\b[^}]*\} from ""@equantic/runtime""");
    }
}
