using System.Reflection;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What the BCL audit resolves a path with (<see cref="RuntimePaths"/>), held both ways: a path the served
/// runtime has, and one it lacks. A resolution that found everything would pass a tree with nothing missing,
/// which is the tree it runs on.
/// </summary>
public class RuntimePathsTests
{
    [Fact]
    public void APath_EndsWhereACallBegins_AndIsNamedOnce()
    {
        RuntimePaths.In("const r = $eq$time$dateTime.compare(this.at, $eq$time$dateTime.now().ticks) + $eq$time$dateTime.compare(a, b); my$eq$not.one();")
            .Should().Equal("$eq$time$dateTime.compare", "$eq$time$dateTime.now");
        RuntimePaths.In("const r = this.at.compareTo(other);").Should().BeEmpty();
    }

    [SkippableFact]
    public void AMemberTheRuntimeLacks_IsMissing_AndOneItHasIsNot()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");

        RuntimePaths.Missing(["$eq$time$dateTime.compare", "$eq$time$timeSpan.zero", "$eq$time$dateTime.noTwinCarriesThis",
                "$eq$no$semantic.of.this"])
            .Should().BeEquivalentTo("$eq$time$dateTime.noTwinCarriesThis", "$eq$no$semantic.of.this");
    }

    /// <summary>A factory is a function, and a function answers these with JavaScript's own: a <c>Length</c>
    /// or a <c>ToString</c> a strategy named on it would read as carried.</summary>
    [SkippableFact]
    public void ANameEveryFunctionAnswers_IsNotTheRuntimes()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");

        string[] inherited = ["$eq$time$dateTime.length", "$eq$time$dateTime.name", "$eq$time$dateTime.toString", "$eq$text$format.name"];
        RuntimePaths.Missing(inherited).Should().BeEquivalentTo(inherited);
    }

    /// <summary>Every helper the compiler names, whether or not a probe of the audit reaches it.</summary>
    [SkippableFact]
    public void EveryHelperTheCompilerNames_IsTheRuntimes()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");

        var helpers = typeof(Eq).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        helpers.Should().NotBeEmpty().And.OnlyContain(helper => helper.StartsWith("$eq$"));
        // A constant that ends where a name goes on is a family's, which a strategy completes with the member's: a guard's
        // method, a function of the class builder's.
        var families = helpers.Where(helper => helper.EndsWith('$')).ToList();
        families.Should().OnlyContain(family => ConformanceRunner.RuntimeExports.Value.Any(name => name.StartsWith(family, StringComparison.Ordinal)),
            "a family none of the runtime's names begins with is one a page finds nothing in");
        RuntimePaths.Missing(helpers.Except(families)).Should().BeEmpty("a page that meets one of these throws a TypeError");
    }
}
