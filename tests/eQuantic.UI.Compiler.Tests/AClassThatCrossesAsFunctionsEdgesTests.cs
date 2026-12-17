using eQuantic.UI.Compiler;
using FluentAssertions;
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
