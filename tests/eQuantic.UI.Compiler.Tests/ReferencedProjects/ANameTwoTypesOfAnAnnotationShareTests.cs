using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A name two types of one annotation share is left off the record (#830, the second round of its review). A record's
/// member of a tuple of two types named <c>Order</c> is declared <c>[Order, Order]</c>, and each of the two types was
/// recorded for both uses: four writes on record for two uses. Two uses no write explains, the name in two strings of
/// prose the count takes for uses (it errs that way on purpose), made the uses as many as the writes on record, and the
/// module's <c>./Order</c> was decided by the records alone, as a write nobody recorded would have been. Left off the
/// record, the name's uses are more than its writes, and the import is decided by every type of the name the module
/// names (<see cref="CompilationResult.ImportsOnTheWalk"/>), the way a third <c>Order</c> an unrecorded writer wrote would
/// be reached.
/// </summary>
public sealed class ANameTwoTypesOfAnAnnotationShareTests
{
    private const string Source =
        """
        namespace A { public sealed record Order(int N); }
        namespace B { public sealed record Order(int N); }

        namespace App
        {
            public sealed record Both((A.Order Mine, B.Order Theirs) Pair)
            {
                public static string Note() => "an Order arrives, " + "the Order leaves";
            }
        }
        """;

    [Fact]
    public void ANameTwoTypesOfOneAnnotationShare_IsLeftOffTheRecord_SoATypeNoWriterRecordedIsStillMeant()
    {
        var tree = CSharpSyntaxTree.ParseText(Source, path: "Probe.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create("Probe", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);

        var both = compiler.CompileSource(Source, "Probe.cs").Single(result => result.ComponentName == "Both");

        both.Success.Should().BeTrue(string.Join("\n", both.Errors.Select(error => error.Message)));
        both.TypeScript.Should().Contain("[Order, Order]", $"the member's annotation names both types by one name:\n{both.TypeScript}");
        both.TypeScript.Should().Contain("'an Order arrives, '", "the prose the count takes for two uses no write explains");
        both.ImportsOnTheWalk.Should().Contain("Order",
            $"the uses of Order are more than the writes on record, so its import is decided by every Order the module names:\n{both.TypeScript}");
    }
}
