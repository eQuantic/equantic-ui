using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A named call written out of its signature's order holds each argument that does something in a temporary, so
/// they run in the order they are written (#1071). A constant and a lambda run nothing and are passed as written.
/// So is a read of a <c>static readonly</c> field whose type shows no initialization (#2470): its statics are plain
/// fields on the twin (<c>TypeInitializer.Orders</c> says no), or it is read from an assembly and its static
/// constructor only builds values. A type whose initializer runs at the first read (a static constructor, an
/// initializer that is not a constant: the twin runs it lazily, and .NET at or before the first access) keeps the
/// temporary, and so does a read through a conversion that runs code or can throw. The two sides executed are in
/// <c>WrittenArgumentOrderConformanceTests</c>.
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

        public static class Lazy
        {
            public static readonly int Small = Pairs.Log(4);
        }

        public readonly struct Money
        {
            public readonly int Value;
            public Money(int value) { Value = value; }
            public static implicit operator Money(int value) => new Money(value);
        }

        public static class Pairs
        {
            public static int Log(int value) => value;
            public static string Pair(int a, int b) => a + "," + b;
            public static string PairLong(long a, long b) => a + "," + b;
            public static string Pay(int a, Money b) => a + ":" + b.Value;
            public static string Hold(int a, object b) => a + ":" + b;
            public static string PayBoth(int a, (Money, int)? b) => a + ":" + b.HasValue;
            public static string Both(int a, (int, int) b) => a + ":" + b.Item1;
            public static string MaybeBoth(int a, (int, int)? b) => a + ":" + b.HasValue;
        }
        """;

    private const string Held = "$n0 = ";

    private static string Emit(string body) => TestHelper.ConvertClass(
        $"{Types}\npublic string Run() {{ return {body}; }}");

    [Fact]
    public void AStaticReadonlyFieldOfATypeWithPlainStatics_IsPassedWhereItIsWritten()
    {
        var emitted = Emit("Pairs.Pair(b: Steps.Small, a: Pairs.Log(1))");

        emitted.Should().NotContain(Held, "the field's place among the arguments is no matter, so it is held in no temporary");
        emitted.Should().Contain("Steps.small", "it is read where the call is made");
    }

    [Fact]
    public void AStaticReadonlyFieldOfATypeWithAStaticConstructor_KeepsItsTemporary()
    {
        Emit("Pairs.Pair(b: Guarded.Small, a: Pairs.Log(1))")
            .Should().Contain(Held, "the type's static constructor runs at the first read, in the order the arguments are written");
    }

    [Fact]
    public void AStaticReadonlyFieldWhoseInitializerRuns_KeepsItsTemporary()
    {
        Emit("Pairs.Pair(b: Lazy.Small, a: Pairs.Log(1))")
            .Should().Contain(Held, "the twin runs the initializer at the first read, which .NET never does after an argument written later");
    }

    [Fact]
    public void AStaticFieldThatIsNotReadonly_KeepsItsTemporary()
    {
        Emit("Pairs.Pair(b: Steps.Moving, a: Pairs.Log(1))")
            .Should().Contain(Held, "another argument may change a field that is not readonly");
    }

    [Fact]
    public void AnUnboxingOfAStaticReadonlyField_KeepsItsTemporary()
    {
        Emit("Pairs.Pair(b: (int)Steps.Boxed, a: Pairs.Log(1))")
            .Should().Contain(Held, "an explicit conversion can throw where it stands, so it keeps its place among the arguments");
    }

    [Fact]
    public void ANarrowingOfAStaticReadonlyFieldInACheckedContext_KeepsItsTemporary()
    {
        TestHelper.ConvertClass($"{Types}\npublic string Run() {{ checked {{ return Pairs.Pair(b: (byte)Steps.Big, a: Pairs.Log(1)); }} }}")
            .Should().Contain(Held, "a checked conversion throws where it stands, so it keeps its place among the arguments");
    }

    [Fact]
    public void AnImplicitConversionOfAStaticReadonlyField_IsPassedWhereItIsWritten()
    {
        Emit("Pairs.PairLong(b: Steps.Small, a: Pairs.Log(1))")
            .Should().NotContain(Held, "an implicit numeric conversion runs nothing that can fail");
    }

    [Fact]
    public void AnImplicitConversionWrittenAsACast_IsWalkedThrough()
    {
        // The cast is a conversion the bound tree wraps the field in, and the argument is not the field until it is walked.
        Emit("Pairs.PairLong(b: (long)Steps.Small, a: Pairs.Log(1))")
            .Should().NotContain(Held, "the cast is an implicit numeric conversion, which runs nothing that can fail");
        Emit("Pairs.Hold(b: (object)Steps.Small, a: Pairs.Log(1))")
            .Should().NotContain(Held, "a boxing runs nothing that can fail");
    }

    [Fact]
    public void AUserDefinedConversionAtTheParameter_KeepsItsTemporary()
    {
        Emit("Pairs.Pay(b: Steps.Small, a: Pairs.Log(1))")
            .Should().Contain(Held, "C# inserts the conversion at the parameter, and it is a call");
    }

    [Fact]
    public void AConstantWithAUserDefinedConversionAtTheParameter_KeepsItsTemporary()
    {
        Emit("Pairs.Pay(b: 5, a: Pairs.Log(1))")
            .Should().Contain(Held, "the constant is converted by a call at the parameter");
    }

    [Fact]
    public void ATupleWhoseElementsConvertAtANullableParameter_KeepsItsTemporary()
    {
        EmitAgainstTheLibrary("Pairs.Both(b: LibPair.Both, a: Pairs.Log(1))")
            .Should().NotContain(Held, "the field itself needs no temporary, so what follows is about the conversion");
        EmitAgainstTheLibrary("Pairs.PayBoth(b: LibPair.Both, a: Pairs.Log(1))")
            .Should().Contain(Held, "an element of the tuple is converted by a call, which the conversion to a nullable tuple does not say");
    }

    [Fact]
    public void ANullableTupleWhoseElementsConvertAtTheParameter_KeepsItsTemporary()
    {
        EmitAgainstTheLibrary("Pairs.MaybeBoth(b: LibPair.Maybe, a: Pairs.Log(1))")
            .Should().NotContain(Held, "the field itself needs no temporary, so what follows is about the conversion");
        EmitAgainstTheLibrary("Pairs.PayBoth(b: LibPair.Maybe, a: Pairs.Log(1))")
            .Should().Contain(Held, "from a nullable tuple to another, an element is still converted by a call");
    }

    private const string LibrarySource = """
        public static class Probe
        {
            public static int Hits;
            public static int Next() => ++Hits;
            public static void Hit() { Hits++; }
        }

        public sealed class Pt
        {
            public readonly int X;
            public Pt(int x) { X = x; }
        }

        public sealed class Noisy
        {
            public readonly int X;
            public Noisy(int x) { Probe.Hit(); X = x; }
        }

        public static class LibSteps
        {
            public static readonly int Small = 4;
        }

        public static class LibPair
        {
            public static readonly (int, int) Both;
            public static readonly (int, int)? Maybe;
        }

        public static class LibGuarded
        {
            static LibGuarded() { }
            public static readonly int Small = 4;
        }

        public static class LibBuilt
        {
            public static readonly Pt Origin = new(1);
        }

        public static class LibLazy
        {
            public static readonly int Small = Probe.Next();
        }

        public static class LibNoisy
        {
            public static readonly Noisy Origin = new(1);
        }

        public sealed class Announced
        {
            static Announced() { Probe.Hit(); }
            public readonly int X;
            public Announced(int x) { X = x; }
        }

        public static class LibBuildsAnnounced
        {
            public static readonly Announced Origin = new(1);
        }

        public sealed class Copy
        {
            public int X;
            public Copy(Copy other) { X = other.X; }
        }

        public static class LibReadsNull
        {
            public static readonly Copy Origin = new(null);
        }

        public sealed class Mark
        {
            public int X;
            public Mark(Mark other) { other.X = 1; }
        }

        public static class LibWritesNull
        {
            public static readonly Mark Origin = new(null);
        }
        """;

    /// <summary>A library written to a file and read as a package's assembly is, since the IL is read from it.</summary>
    private static readonly PortableExecutableReference Library = Compile(LibrarySource, new EmitOptions());

    /// <summary>The same library as a build hands it to eqc when the app references its project: the assembly the
    /// compiler writes under <c>obj/ref</c>, with no body and no private member.</summary>
    private static readonly PortableExecutableReference LibraryOfAProject =
        Compile(LibrarySource, new EmitOptions(metadataOnly: true, includePrivateMembers: false));

    private static PortableExecutableReference Compile(string source, EmitOptions options)
    {
        var compilation = CSharpCompilation.Create("Library", [CSharpSyntaxTree.ParseText(source)],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(path => (MetadataReference)TestReferences.Of(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var path = Path.Combine(Directory.CreateTempSubdirectory("eq-static-readonly-").FullName, "Library.dll");
        using (var file = File.Create(path))
        {
            var emitted = compilation.Emit(file, options: options);
            emitted.Success.Should().BeTrue(string.Join("\n", emitted.Diagnostics));
        }
        return (PortableExecutableReference)TestReferences.Of(path);
    }

    private static string EmitAgainstTheLibrary(string body, PortableExecutableReference? library = null) => TestHelper.ConvertClass(
        $"{Types}\npublic string Run() {{ return {body}; }}", references: [library ?? Library]);

    [Fact]
    public void AStaticReadonlyFieldOfAnAssemblysTypeThatOnlyHoldsAConstant_IsPassedWhereItIsWritten()
    {
        EmitAgainstTheLibrary("Pairs.Pair(b: LibSteps.Small, a: Pairs.Log(1))")
            .Should().NotContain(Held, "the image marks the type beforefieldinit and its initializer is a literal");
    }

    [Fact]
    public void AStaticReadonlyFieldOfAnAssemblysTypeThatBuildsAValue_IsPassedWhereItIsWritten()
    {
        EmitAgainstTheLibrary("Pairs.Hold(b: LibBuilt.Origin, a: Pairs.Log(1))")
            .Should().NotContain(Held, "the initializer builds a value through a constructor that only stores its arguments");
    }

    [Fact]
    public void AStaticReadonlyFieldOfAnAssemblysTypeWithAStaticConstructor_KeepsItsTemporary()
    {
        EmitAgainstTheLibrary("Pairs.Pair(b: LibGuarded.Small, a: Pairs.Log(1))")
            .Should().Contain(Held, "the type's static constructor runs at the first read");
    }

    [Fact]
    public void AStaticReadonlyFieldOfAnAssemblysTypeWhoseInitializerCallsAMethod_KeepsItsTemporary()
    {
        EmitAgainstTheLibrary("Pairs.Pair(b: LibLazy.Small, a: Pairs.Log(1))")
            .Should().Contain(Held, "the initializer calls a method, which the twin runs at the first read");
    }

    [Fact]
    public void AStaticReadonlyFieldOfAnAssemblysTypeWhoseConstructorCallsAMethod_KeepsItsTemporary()
    {
        EmitAgainstTheLibrary("Pairs.Hold(b: LibNoisy.Origin, a: Pairs.Log(1))")
            .Should().Contain(Held, "the constructor the initializer calls does something");
    }

    [Theory]
    [InlineData("LibBuildsAnnounced", "the first construction of the type runs its static constructor")]
    [InlineData("LibReadsNull", "the constructor reads a field of an object that is null, which throws")]
    [InlineData("LibWritesNull", "the constructor writes a field of an object that is null, which throws")]
    public void AStaticReadonlyFieldBuiltByAConstructorThatCanBeSeen_KeepsItsTemporary(string type, string why)
    {
        EmitAgainstTheLibrary($"Pairs.Hold(b: {type}.Origin, a: Pairs.Log(1))").Should().Contain(Held, why);
    }

    /// <summary>A reference assembly holds no static constructor, whatever the type's initializer does.</summary>
    [Fact]
    public void AStaticReadonlyFieldReadFromAReferenceAssembly_KeepsItsTemporary()
    {
        EmitAgainstTheLibrary("Pairs.Pair(b: LibLazy.Small, a: Pairs.Log(1))", LibraryOfAProject)
            .Should().Contain(Held, "nothing in the image says that the initializer calls a method");
    }

    /// <summary>
    /// The statics of the vocabulary that an app passes by name, read from the Primitives assembly as an app reads
    /// them. The twin of each is a plain field of a hand-written module, and what it is built from is a
    /// constructor that stores its arguments. A static that comes to do more (a call in its initializer, a
    /// constructor that does something) is a read that keeps its place, and fails here, named.
    /// </summary>
    [Theory]
    [InlineData("SizeValue", "Fill", "fill")]
    [InlineData("SizeValue", "Hug", "hug")]
    [InlineData("EdgeInsets", "Zero", "zero")]
    [InlineData("CornerRadii", "Zero", "zero")]
    [InlineData("Point", "Zero", "zero")]
    [InlineData("Size", "Zero", "zero")]
    [InlineData("Color", "Black", "black")]
    public void AStaticReadonlyOfTheVocabulary_IsPassedWhereItIsWritten(string type, string field, string twin)
    {
        var emitted = Emit($"Pairs.Hold(b: eQuantic.UI.Primitives.{type}.{field}, a: Pairs.Log(1))");

        emitted.Should().Contain($"{type}.{twin}", "the call reads the field");
        emitted.Should().NotContain(Held, $"{type}.{field} is built from literals and holds still, whenever it is read");
    }
}
