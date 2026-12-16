using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A named call written out of its signature's order holds each argument that does something in a temporary, so
/// they run in the order they are written (#1071). A constant and a lambda run nothing and are passed as written.
/// So is a read of a <c>static readonly</c> field of a type with no static constructor of its own (#2470): the
/// field holds one value from the first access on, and the type's initializer is allowed to run at any point
/// before it (<c>beforefieldinit</c>), so where among the arguments the field is read is no matter. A type WITH a
/// static constructor runs it at the first access, so its place among the arguments is observable and the read
/// keeps its temporary. The two sides executed are in <c>WrittenArgumentOrderConformanceTests</c>.
/// </summary>
public class AStaticReadonlyReadKeepsItsPlaceTests
{
    private const string Types = """
        public static class Steps
        {
            public static readonly int Small = 4;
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
}
