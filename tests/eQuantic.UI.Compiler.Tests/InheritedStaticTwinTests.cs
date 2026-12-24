using System.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// Which statics a twin writes as accessors for the classes that derive from it (#2885): the ones C# can write through a
/// derived class's name, which a field answers with a second property on that class. What the browser does with them is
/// <c>InheritedStaticConformanceTests</c>'.
/// </summary>
public class InheritedStaticTwinTests
{
    private static string Twin(string source, string name) =>
        new ComponentCompiler().CompileSource(source, "Probe.cs").Single(result => result.ComponentName == name).TypeScript;

    [Theory]
    [InlineData("public class Bag { public static int Count; }")]
    [InlineData("public class Bag { public static int Count { get; set; } }")]
    [InlineData("public class Bag { public static int Count = 3; }")]
    [InlineData("public abstract class Bag { protected static int Count { get; set; } }")]
    [InlineData("public record Bag { public static int Count; }")]
    [InlineData("public class Bag { static int Count; static void Add() => Kid.Count++; } public class Kid : Bag { }")]
    [InlineData("public class Bag { public static int Count { get; private set; } static class In { static void Add() => Kid.Count++; } } public class Kid : Bag { }")]
    public void AStaticADerivedClassMayWrite_IsAnAccessorPair(string source) =>
        Twin(source, "Bag").Should().Contain("static get count()").And.Contain("static set count(").And.NotContain("static count");

    /// <summary>Nothing writes one through another name: nothing derives from its type, only the initialization writes it, or
    /// its writes are private and its own class names it as its own.
    /// A generic class's closed types share a twin, so its statics stay where a derived class's write makes its own
    /// (#2813).</summary>
    [Theory]
    [InlineData("public sealed class Bag { public static int Count; }")]
    [InlineData("public static class Bag { public static int Count; }")]
    [InlineData("public struct Bag { public static int Count; }")]
    [InlineData("public record struct Bag { public static int Count; }")]
    [InlineData("public class Bag { public static readonly int Count = 3; }")]
    [InlineData("public class Bag { public static int Count { get; } = 3; }")]
    [InlineData("public class Bag { public const int Count = 3; }")]
    [InlineData("public class Bag { private static int Count; static void Add() { Count++; Bag.Count++; } }")]
    [InlineData("public class Bag { public static int Count { get; private set; } static void Add() => Count++; }")]
    [InlineData("public class Bag<T> { public static int Count; }")]
    public void AStaticNothingWritesThroughAnotherName_IsAField(string source) =>
        Twin(source, "Bag").Should().Contain("static count").And.NotContain("$init");
}
