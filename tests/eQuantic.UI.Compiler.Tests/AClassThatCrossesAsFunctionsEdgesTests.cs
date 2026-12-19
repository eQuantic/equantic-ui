using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The two edges of a static class that crosses as functions (#2243). A function's module is named <c>Owner$member</c>
/// camel-cased, and a nested type's <c>Owner$Nested</c>, so two names C# tells apart only by case wrote two modules into
/// one file on the disks of macOS and Windows. And a runtime type compared with <c>typeof</c> such a class named a class
/// no module is written for, and the bundle failed on its import.
/// </summary>
public class AClassThatCrossesAsFunctionsEdgesTests
{
    /// <summary>A nested type <c>Net</c> beside a method <c>net</c> would write <c>Prices$Net</c> and <c>Prices$net</c>, so the
    /// class stays whole. A constant <c>Net</c> beside it already holds a name of its own (<c>Prices$net$</c>), as a member
    /// that meets a method's name does, and the class still crosses as functions.</summary>
    [Theory]
    [InlineData("public sealed class Net { public int Value { get; init; } }", true)]
    [InlineData("public const int Net = 3;", false)]
    public void NoTwoModulesOfTheClass_ShareAFileOnADiskThatIgnoresCase(string beside, bool staysWhole)
    {
        var results = ProjectProbe.Compile($$"""
            namespace Demo;

            public static class Prices
            {
                {{beside}}
                public static int net(int value) => value;
            }
            """);

        var modules = results.Select(result => result.ComponentName).ToList();
        modules.GroupBy(module => module, StringComparer.OrdinalIgnoreCase).Should().OnlyContain(names => names.Count() == 1,
            $"no two modules share a file on a disk that ignores case: {string.Join(", ", modules)}");
        modules.Contains("Prices").Should().Be(staysWhole, $"the class stays whole only where two names would meet: {string.Join(", ", modules)}");
    }

    /// <summary>
    /// The runtime's modules are written from a library's source, where a private member is in sight, and an app reads
    /// the same class from its assembly, which shows only what is public. A private member that meets a public one in
    /// case keeps the class whole where it is written, so it must keep it whole where it is read, or the app imports a
    /// function the runtime does not export.
    /// </summary>
    [Theory]
    [InlineData("public static int Net(int value) => value;\n    private sealed class net { }", false)]
    [InlineData("public sealed class Net { }\n    private static int net(int value) => value;", false)]
    [InlineData("public sealed class Gross { }\n    private static int net(int value) => value;", true)]
    public void AClassAnswersAlikeWhereItIsWrittenAndWhereAnAppReadsIt(string members, bool crosses)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location))
            .ToList();
        var library = CSharpCompilation.Create("Library",
            [CSharpSyntaxTree.ParseText($$"""
                namespace Demo;

                [eQuantic.UI.Primitives.TwinIsTranspiled]
                public static class Prices
                {
                    {{members}}
                }
                """, ParseDefaults.Options)],
            references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        library.Emit(image).Success.Should().BeTrue("the library builds");
        var app = CSharpCompilation.Create("App", [], references.Append(MetadataReference.CreateFromImage(image.ToArray())),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var written = library.GetTypeByMetadataName("Demo.Prices").CrossesAsFunctions();
        var read = app.GetTypeByMetadataName("Demo.Prices").CrossesAsFunctions();

        (written, read).Should().Be((crosses, crosses), "the class is one shape where it is written and where an app reads it");
    }

    /// <summary>
    /// Through the build an app takes: such a class crossing as functions wrote <c>Prices$Net</c> and <c>Prices$net</c>,
    /// which the writer refuses as one file (EQ1005), so a class C# accepts failed the build. Whole, it builds, and the
    /// page reaches the method on the class and the record in its own module.
    /// </summary>
    [Fact]
    public void AClassWithANestedTypeAndAMethodThatDifferInCase_Builds()
    {
        using var solution = new ReferencedProjects.Solution()
            .App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Model/Prices.cs", "namespace App;\n\npublic static class Prices\n{\n    public sealed record Net(int Value);\n"
                    + "    public static int net(int value) => value * 2;\n}\n"),
                ("Screens/Home.cs", """
                    using eQuantic.UI.Primitives;

                    namespace App.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) =>
                            Text($"{Prices.net(new Prices.Net(2).Value)}", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                    }
                    """),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Prices").Should().Contain("export class Prices").And.Contain("static net(",
            "the class stays whole, its method one of its own");
        // Read by the record's name, the one file a disk that ignores case holds for both names: it is the record's.
        built.Module("Prices$Net").Should().Contain("export class Prices$Net").And.NotContain("export function",
            "no function module was written over the record's");
    }

    [Fact]
    public void AClassWhoseNamesDifferInMoreThanCase_StillCrossesAsFunctions() =>
        ProjectProbe.Compile("""
            namespace Demo;

            public static class Prices
            {
                public sealed class Gross { public int Value { get; init; } }
                public static int net(int value) => value;
            }
            """).Select(result => result.ComponentName).Should().Contain("Prices$net",
            "only a name that one file would hold twice keeps the class whole");

    [Fact]
    public void TheOverloadsOfOneMethod_AreOneMember() =>
        ProjectProbe.Compile("""
            namespace Demo;

            public static class Prices
            {
                public static int Net(int value) => value;
                public static int Net(int value, int rate) => value * rate;
            }
            """).Select(result => result.ComponentName).Should().NotContain("Prices",
            "two overloads share one C# name, which is no collision of two members");

    [Fact]
    public void ARuntimeTypeComparedWithSuchAClass_IsRefusedNamingIt()
    {
        var results = ProjectProbe.Compile("""
            using eQuantic.UI.Primitives;

            namespace Demo;

            public static class Prices
            {
                public static int Twice(int value) => value * 2;
            }

            [Page("/probe")]
            public sealed class Probe : StatelessComponent
            {
                public object Held { get; init; } = 1;

                public override VisualNode Build(ComponentContext context) =>
                    new Text(Held.GetType() == typeof(Prices) ? "prices" : "other", TypeRole.BodyM);
            }
            """);

        var probe = results.Single(result => result.ComponentName == "Probe");
        var errors = string.Join("\n", probe.Errors.Select(error => $"{error.Code}: {error.Message}"));
        errors.Should().Contain("EQ2004").And.Contain("Demo.Prices", "the refusal names the class");
        probe.TypeScript.Should().NotContain("from \"./Prices\"", "no module of a class that crosses as functions is imported");
    }
}
