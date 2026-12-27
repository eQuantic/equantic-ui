using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A pattern holds what it reads only where the reads can be told apart (#3062, #3063): what an operation that writes nothing
/// reads stands where it was written. What the operations answer is <c>PatternReadsConformanceTests</c>.
/// </summary>
public class PatternReadsTests
{
    private const string Types = """
        using System;
        using System.Collections.Generic;
        namespace NS;
        public class Gate { public int State { get; set; } = 1; public int Field = 1; public bool Move() { State = 2; return false; } public bool Open() => Field > 1; }
        public class Rack { public List<int> All = new() { 1, 2 }; public int Count => All.Count; public int this[int at] => All[at]; }

        """;

    private static string Method(string body)
    {
        var results = new ComponentCompiler().CompileSource(Types + "public class Kit { public int Of(Gate g, Rack r) => " + body + "; }\n", "Probe.cs").ToList();
        results.SelectMany(result => result.Errors).Should().BeEmpty();
        return results.Single(result => result.ComponentName == "Kit").TypeScript;
    }

    [Theory]
    [InlineData("g switch { { State: 1 } when g.Open() => 10, { State: 1 } => 20, _ => 30 }", false, "its guard reads and writes nothing")]
    [InlineData("g switch { { State: 1 } when g.Field > 1 => 10, { State: 1 } => 20, _ => 30 }", false, "its guard is a comparison")]
    [InlineData("g switch { { State: 2 } => 10, { State: 1 or 3 } when g.Move() => 20, _ => 30 }", false, "no pattern reads after the guard that writes")]
    [InlineData("g switch { { State: 1 } when g.Move() => 10, null => 20, Gate => 30 }", false, "the patterns after the guard read no part")]
    [InlineData("g switch { { State: 1 } when g.Move() => 10, { State: 1 } => 20, _ => 30 }", true, "the second pattern reads after the guard wrote")]
    public void AMatch_HoldsWhatItReads_OnlyWhereSomethingWritesBetweenTwoReads(string match, bool held, string because)
    {
        var written = Method(match);

        if (held) written.Should().Contain("$p", because);
        else written.Should().NotContain("$p", because);
    }

    /// <summary>The SDK's own twins read an internal member of a library their compilation holds as an assembly, which the model
    /// binds to nothing: the runtime's maps were not written, and its build stopped (#3062).</summary>
    [Fact]
    public void AMemberTheModelBindsToNothing_IsKnownByItsName()
    {
        var results = new ComponentCompiler { SymbolsAreAuthoritative = false }.CompileSource(Types
            + "public class Kit { public int Of(Gate g) => g switch { { Hidden: 1, Other: 2 } when g.Move() => 10, { Hidden: 1 } => 20, _ => 30 }; }\n", "Probe.cs").ToList();

        results.SelectMany(result => result.Errors).Should().BeEmpty();
        results.Single(result => result.ComponentName == "Kit").TypeScript.Should().MatchRegex(
            @"\(\$p(\d+)_0 \?\? \(\$p\1_0 = \[\$s\.hidden\]\)\)\[0\] === 1 && \$s\.other === 2.*\$p\1_0 = \[\$s\.hidden\]\)\)\[0\] === 1",
            "both arms read one Hidden by one name, and Other is another member of the same value");
    }

    [Fact]
    public void AnIndexerOfTheApps_IsAskedOnceForAnElementTwoTestsRead() =>
        Method("r is [2 or 1, ..] ? 1 : 0").Should().Contain("$p", "running the app's own code again costs what it costs").And.Contain(".item(0)");
}
