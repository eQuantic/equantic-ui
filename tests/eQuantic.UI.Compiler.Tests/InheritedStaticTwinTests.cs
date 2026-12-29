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
    [InlineData("public class Bag : eQuantic.UI.Web.HtmlElement { public static int Count { get; set; } public override eQuantic.UI.Web.HtmlNode Render() => new() { Tag = \"i\" }; }")]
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

    /// <summary>A store of its own is on the class that declares it from the start: made by the first write, it went to the
    /// one a base class holds under that name.</summary>
    [Theory]
    [InlineData("public sealed class Kid { public static string Label => field ??= \"kid\"; }", "static $label: string | null = null")]
    [InlineData("public sealed class Kid { public static string? Label { get; set => field = value; } }", "static $label: string | null = null")]
    [InlineData("public sealed class Kid { public static int Next => ++field; }", "static $next: number = 0")]
    [InlineData("public sealed class Kid : eQuantic.UI.Primitives.StatelessComponent { public static event System.Action? Rang; public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => null!; }", "static rang: (() => void) | null = null")]
    public void AStaticsOwnStore_StartsOnTheClassThatDeclaresIt(string source, string written) => Twin(source, "Kid").Should().Contain(written);

    /// <summary>JavaScript gives each class a <c>name</c> and a <c>length</c>, so a derived class hands its base's on, unless its
    /// own twin holds that name. A field of its own does not: it moves past the names it inherits, to <c>name$</c>.</summary>
    [Theory]
    [InlineData("public class Kid : Bag { }", true)]
    [InlineData("public class Kid : Bag { public string Name = \"\"; }", true)]
    [InlineData("public class Kid : Bag { public new static string Name = \"k\"; }", true)]
    [InlineData("public class Kid : Bag { public new static string Name => \"k\"; }", false)]
    [InlineData("public class Kid : Bag { public new static string Name() => \"k\"; }", false)]
    [InlineData("public class Kid { }", false)]
    public void ANameEveryClassHas_IsHandedOnFromTheBase(string kid, bool handed) =>
        Twin("public class Bag { public static string Name = \"b\"; } " + kid, "Kid").Contains("super.name").Should().Be(handed);
}
