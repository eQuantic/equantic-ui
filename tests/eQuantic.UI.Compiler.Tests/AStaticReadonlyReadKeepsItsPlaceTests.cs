using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A named call written out of its signature's order holds each argument that does something in a temporary, so
/// they run in the order they are written (#1071). A constant and a lambda run nothing and are passed as written.
/// So is a read of a <c>static readonly</c> field of a type with no static constructor of its own (#2470): the
/// field holds one value from the first access on, and the type's initializer is allowed to run at any point
/// before it (<c>beforefieldinit</c>), so where among the arguments the field is read is no matter. A type WITH a
/// static constructor runs it at the first access, so its place among the arguments is observable and the read
/// keeps its temporary. The two sides executed are in <c>WrittenArgumentOrderConformanceTests</c>. A type from
/// another assembly, which eqc reads as metadata (the vocabulary is one), says the same through its
/// <c>beforefieldinit</c> flag: the C# compiler gives its field initializers a static constructor in the image
/// whichever way it is declared, which says nothing of whether the author wrote one.
/// </summary>
public class AStaticReadonlyReadKeepsItsPlaceTests
{
    private const string Types = """
        public static class Steps
        {
            public static readonly int Small = 4;
            public static readonly int Big = 300;
            public static readonly object Boxed = "text";
            public static int Moving = 4;
            public const int Fixed = 5;
        }

        public static class Guarded
        {
            static Guarded() { }
            public static readonly int Small = 4;
        }

        public static class Pairs
        {
            public static int Log(int value) => value;
            public static string Pair(int a, int b) => a + "," + b;
            public static string PairLong(long a, long b) => a + "," + b;
        }
        """;

    private static string Emit(string body) => TestHelper.ConvertClass(
        $"{Types}\npublic string Run() {{ return {body}; }}");

    [Fact]
    public void AStaticReadonlyFieldOfATypeWithNoStaticConstructor_IsPassedWhereItIsWritten()
    {
        var emitted = Emit("Pairs.Pair(b: Steps.Small, a: Pairs.Log(1))");

        emitted.Should().NotContain("$n", "the field's place among the arguments is no matter, so it is held in no temporary");
        emitted.Should().Contain("Steps.small", "it is read where the call is made");
    }

    [Fact]
    public void AStaticReadonlyFieldOfATypeWithAStaticConstructor_KeepsItsTemporary()
    {
        Emit("Pairs.Pair(b: Guarded.Small, a: Pairs.Log(1))")
            .Should().Contain("$n", "the type's static constructor runs at the first read, in the order the arguments are written");
    }

    [Fact]
    public void AStaticFieldThatIsNotReadonly_KeepsItsTemporary()
    {
        Emit("Pairs.Pair(b: Steps.Moving, a: Pairs.Log(1))")
            .Should().Contain("$n", "another argument may change a field that is not readonly");
    }

    [Fact]
    public void AnUnboxingOfAStaticReadonlyField_KeepsItsTemporary()
    {
        Emit("Pairs.Pair(b: (int)Steps.Boxed, a: Pairs.Log(1))")
            .Should().Contain("$n0 = ", "an explicit conversion can throw where it stands, so it keeps its place among the arguments");
    }

    [Fact]
    public void ANarrowingOfAStaticReadonlyFieldInACheckedContext_KeepsItsTemporary()
    {
        TestHelper.ConvertClass($"{Types}\npublic string Run() {{ checked {{ return Pairs.Pair(b: (byte)Steps.Big, a: Pairs.Log(1)); }} }}")
            .Should().Contain("$n0 = ", "a checked conversion throws where it stands, so it keeps its place among the arguments");
    }

    [Fact]
    public void AnImplicitConversionOfAStaticReadonlyField_IsPassedWhereItIsWritten()
    {
        Emit("Pairs.PairLong(b: Steps.Small, a: Pairs.Log(1))")
            .Should().NotContain("$n", "an implicit numeric conversion runs nothing that can fail");
    }

    /// <summary>A library compiled to an image the test's compilation reads as metadata, as eqc reads the vocabulary.</summary>
    private static readonly PortableExecutableReference Library = Compile("""
        public static class LibSteps
        {
            public static readonly int Small = 4;
        }

        public static class LibGuarded
        {
            static LibGuarded() { }
            public static readonly int Small = 4;
        }
        """);

    private static PortableExecutableReference Compile(string source)
    {
        var compilation = CSharpCompilation.Create("Library", [CSharpSyntaxTree.ParseText(source)],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(path => (MetadataReference)TestReferences.Of(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        emitted.Success.Should().BeTrue(string.Join("\n", emitted.Diagnostics));
        return MetadataReference.CreateFromImage(image.ToArray());
    }

    private static string EmitAgainstTheLibrary(string body) => TestHelper.ConvertClass(
        $"{Types}\npublic string Run() {{ return {body}; }}", references: [Library]);

    [Fact]
    public void AStaticReadonlyFieldOfATypeFromMetadataWithNoStaticConstructor_IsPassedWhereItIsWritten()
    {
        EmitAgainstTheLibrary("Pairs.Pair(b: LibSteps.Small, a: Pairs.Log(1))")
            .Should().NotContain("$n", "the image marks the type beforefieldinit, which is what no static constructor of its own means there");
    }

    [Fact]
    public void AStaticReadonlyFieldOfATypeFromMetadataWithAStaticConstructor_KeepsItsTemporary()
    {
        EmitAgainstTheLibrary("Pairs.Pair(b: LibGuarded.Small, a: Pairs.Log(1))")
            .Should().Contain("$n", "the type's static constructor runs at the first read");
    }
}
