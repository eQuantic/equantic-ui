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
    [Fact]
    public void AClassWhoseModulesDifferOnlyInCase_StaysOneClass()
    {
        var results = ProjectProbe.Compile("""
            namespace Demo;

            public static class Prices
            {
                public sealed class Net { public int Value { get; init; } }
                public static int net(int value) => value;
            }
            """);

        var modules = results.Select(result => result.ComponentName).ToList();
        modules.GroupBy(module => module, StringComparer.OrdinalIgnoreCase).Should().OnlyContain(names => names.Count() == 1,
            $"no two modules share a file on a disk that ignores case: {string.Join(", ", modules)}");
        modules.Should().Contain("Prices", "the class stays whole, its method one of its own");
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
