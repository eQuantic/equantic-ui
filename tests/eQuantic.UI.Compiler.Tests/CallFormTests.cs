using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What a call is written as where a run cannot tell it, or where no run reaches it: an extension over <c>this ref</c>, whose
/// class the conformance harness does not carry, and the calls and writes that need nothing more than they had. What each
/// form answers is held by <c>CallFormConformanceTests</c> and <c>ValueCopyConformanceTests</c>.
/// </summary>
public class CallFormTests
{
    private const string Types = """
        public struct Cell { public int Value; public void Add(int by) { Value += by; } }
        public class Put { public Cell At; public int Count; public int Keep(Cell c) { At = c; return 5; } }
        public static class Cells
        {
            public static void Bump(this ref Cell cell) { cell.Value++; }
            public static void Reset(this ref Cell cell, Cell to) { cell = to; cell.Value++; }
            public static Cell Taken(this ref Cell cell) { var was = cell; cell.Value = 0; return was; }
        }
        """;

    private static string Convert(string member, string name)
    {
        var tree = CSharpSyntaxTree.ParseText(Types + "\npublic class Wrapper { private Put put = new Put(); " + member + " }");
        var compilation = CSharpCompilation.Create("probe", [tree], [TestReferences.Of(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var converter = new CSharpToJsConverter();
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(declared => declared.Identifier.ValueText == name);
        return string.Join(' ', converter.Convert(method.Body!).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// The receiver of an extension over <c>this ref</c> is the caller's variable, and no call hands it back: a member and the
    /// whole of it are written in place on the value the caller gave the variable for itself, and what the method takes from it
    /// is a copy (#2686).
    /// </summary>
    [Theory]
    [InlineData("Reset", "Object.assign(cell, to);")]
    [InlineData("Taken", "let was = cell.$clone();")]
    public void TheReceiverOfARefExtension_IsWrittenInPlace(string method, string written) =>
        Convert("", method).Should().Contain(written);

    [Fact]
    public void ACallOfARefExtension_GivesTheVariableItsOwnCopyFirst() =>
        Convert("public int Run() { var a = new Cell(); var b = a; a.Bump(); return b.Value; }", "Run")
            .Should().MatchRegex(@"\(a = a\.\$clone\(\), \S*bump\(a\)\);");

    /// <summary>
    /// The value is evaluated ahead of the copy only where it can reach what is written into: a local no lambda names is out of
    /// reach of any method it is not handed to, and arithmetic, a constant and the platform's own functions over numbers run no
    /// code of the app.
    /// </summary>
    [Theory]
    [InlineData("var a = new Cell(); a.Value = 4;", "(a = a.$clone(), a.value = 4)")]
    [InlineData("var a = new Cell(); a.Value = put.Keep(default);", "(a = a.$clone(), a.value = this.put.keep(")]
    [InlineData("var a = new Cell(); a.Add(put.Count);", "(a = a.$clone(), a.add(this.put.count))")]
    [InlineData("put.At.Value = System.Math.Max(put.Count, 3);", "(this.put.at = this.put.at.$clone(), this.put.at.value = Math.max(")]
    [InlineData("var a = new Cell(); a.Value = put.Keep(a);", "(($v0) => (a = a.$clone(), a.value = $v0))(this.put.keep(a))")]
    public void TheValueIsEvaluatedAheadOfTheCopy_OnlyWhereItCanReachIt(string body, string written) =>
        Convert($"public void Run() {{ {body} }}", "Run").Should().Contain(written);

    private const string Constructors = """
        using System;

        public struct Cell { public int Value; }
        public class Counted { public int N; public Counted(ref int n) { n++; N = n; } public Counted(int n, out string s) { s = "x"; N = n; } }
        public class Told : Counted { public Told(ref int n) : base(ref n) { } }
        public class Chained { public Chained(ref int n) { n = 4; } public Chained() : this(ref Shared) { } public static int Shared; }
        public class Peek { public int Two; public Peek(ref int n) { Two = n * 2; } public Peek(ref Cell c) { c.Value = 9; } }
        public class Hold<T> { public Hold(ref T slot, T to) { slot = to; } }
        public class Twice(ref int n) { public int Two = n * 2; }
        public class Next(ref int n) { public int Was = n++; }
        public class Passed(ref int n) : Counted(ref n);

        """;

    /// <summary>
    /// A JavaScript constructor answers the object it builds and nothing else, so what it assigns to an out, or to a ref no
    /// value can be written in place for, would reach nobody: the variable kept what it held. The build says so, on the
    /// argument, and nothing of one the constructor only reads or writes in place.
    /// </summary>
    [Theory]
    [InlineData("int n = 1; new Counted(ref n);", "ref n", "'n'")]
    [InlineData("new Counted(1, out var s);", "out var s", "'s'")]
    [InlineData("new Counted(1, out _);", null, null)]
    [InlineData("new Counted(s: out var t, n: 1);", "s: out var t", "'s'")]
    [InlineData("Cell c = default; new Hold<Cell>(ref c, default);", "ref c", "'slot'")]
    [InlineData("int n = 1; new Peek(ref n);", null, null)]
    [InlineData("int n = 1; new Twice(ref n);", null, null)]
    [InlineData("int n = 1; new Next(ref n);", "ref n", "'n'")]
    [InlineData("int n = 1; new Passed(ref n);", "ref n", "'n'")]
    [InlineData("Cell c = default; new Peek(ref c);", null, null)]
    [InlineData("var at = new DateTime(2026, 1, 1);", null, null)]
    public void WhatAConstructorWouldHaveToHandBack_IsRefused(string body, string? argument, string? parameter)
    {
        var source = Constructors + $"public class Made {{ public void Run() {{ {body} }} }}\n";
        var errors = Errors(source, "Made");
        if (argument is null)
        {
            errors.Should().BeEmpty();
            return;
        }
        var error = errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("EQ2004");
        error.Message.Should().Contain(parameter);
        PositionOf(error).Should().Be(PositionIn(source, body, argument));
    }

    /// <summary>As in a <c>new</c>, in what a constructor hands its base's or another of its own.</summary>
    [Theory]
    [InlineData("Told", "base(", "ref n")]
    [InlineData("Passed", ": Counted(", "ref n")]
    [InlineData("Chained", "this(", "ref Shared")]
    public void WhatAConstructorsInitializerWouldHaveToHandBack_IsRefused(string type, string clause, string argument)
    {
        var error = Errors(Constructors, type).Should().ContainSingle().Subject;
        error.Code.Should().Be("EQ2004");
        PositionOf(error).Should().Be(PositionIn(Constructors, clause + argument, argument));
    }

    /// <summary>
    /// A member of an extension block answers its value alone, so one that assigns a receiver no value can be written in place
    /// for is refused, where the caller's variable kept what it held. One that only reads it, or writes a value, is written.
    /// </summary>
    [Theory]
    [InlineData("extension(ref int n) { public void Raise() { n++; } }", true)]
    [InlineData("extension(ref int n) { public int Raised() => n += 2; }", true)]
    [InlineData("extension(ref int n) { public int Next => ++n; }", true)]
    [InlineData("extension(ref int n) { public void Read(string s) { int.TryParse(s, out n); } }", true)]
    [InlineData("extension<T>(ref T slot) where T : struct { public void Put(T to) { slot = to; } }", true)]
    [InlineData("extension(ref int n) { public int Doubled => n * 2; public int Plus(int by) => n + by; }", false)]
    [InlineData("extension(ref Cell c) { public void Zero() { c = default; } }", false)]
    [InlineData("extension(int n) { public int Raised() { n++; return n; } }", false)]
    public void AnExtensionBlockThatAssignsANumberByRef_IsRefused(string block, bool isRefused)
    {
        var errors = Errors(Constructors + $"public static class Parts {{ {block} }}\n", "Parts");
        if (isRefused) errors.Should().ContainSingle().Which.Code.Should().Be("EQ2008");
        else errors.Should().BeEmpty();
    }

    /// <summary>
    /// A call read without the parentheses around its method is a tree of its own, and what is said about its nodes is said
    /// where they are written.
    /// </summary>
    [Theory]
    [InlineData("return ((Twice))(AppContext.BaseDirectory.Normalize());", "AppContext.BaseDirectory.Normalize")]
    [InlineData("return (((Twice)))(1 + ((Twice))(AppContext.BaseDirectory.Normalize()));", "AppContext.BaseDirectory.Normalize")]
    [InlineData("return ((Twice))(1..3);", "1..3")]
    [InlineData("return (((Twice)))(1 + ((Twice))(1..3));", "1..3")]
    public void AnErrorInsideAFreedCall_NamesItsOwnPlace(string body, string at)
    {
        var source = $"using System;\n\npublic class Freed\n{{\n    int Twice(object x) => 2;\n    public int Run()\n    {{\n        {body}\n    }}\n}}\n";
        var plain = source.Replace("(((Twice)))", "Twice").Replace("((Twice))", "Twice");
        var errors = Errors(source, "Freed");
        errors.Select(error => error.Code).Should().Equal(Errors(plain, "Freed").Select(error => error.Code)).And.NotBeEmpty();
        errors.Select(PositionOf).Should().AllBeEquivalentTo(PositionIn(source, body, at));
    }

    private static (int Line, int Column) PositionOf(CompilationError error) => (error.Line, error.Column);

    /// <summary>The 1-based line and column of <paramref name="part"/>, inside the first <paramref name="within"/>.</summary>
    private static (int Line, int Column) PositionIn(string source, string within, string part)
    {
        var around = source.IndexOf(within, StringComparison.Ordinal);
        var at = source.IndexOf(part, around, StringComparison.Ordinal);
        return (source[..at].Count(character => character == '\n') + 1, at - source.LastIndexOf('\n', at));
    }

    private static IReadOnlyList<CompilationError> Errors(string source, string name)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options, path: "Probe.cs");
        var compilation = CSharpCompilation.Create("Probe", [tree],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).Select(path => (MetadataReference)TestReferences.Of(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        return compiler.CompileSource(source, "Probe.cs").Single(result => result.ComponentName == name).Errors;
    }
}
