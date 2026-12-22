using System.Linq;
using Xunit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// An EXPLICIT C# local type crosses as a TypeScript annotation — exactly when it matters.
/// <para>
/// `VisualNode menu = new Anchored(...)` declares the base on purpose: the variable is reassigned
/// to a Shortcut two lines later. Unannotated, TypeScript infers the derived type and rejects the
/// reassignment — which is how the transpiled Menu turned red the day it grew keyboard bindings,
/// caught by tsc and by nothing else (vitest does not type-check).
/// </para>
/// </summary>
public class LocalTypeAnnotationTests
{
    private readonly CSharpToJsConverter _converter = new();

    // TypeScript, which is what the annotation is for: plain JavaScript carries none, since the
    // playground and the design host run it as written (PlainJavaScriptSyntaxTests).
    public LocalTypeAnnotationTests() => _converter.EmitTypeAnnotations(true);

    private string Convert(string bodyCode)
    {
        // A REAL semantic model: the widening rule compares the declared type against the
        // initializer's, and both have to resolve for the comparison to mean anything.
        var classCode = "class Base { } class A : Base { } class B : Base { } struct Dot { public int X; }\n"
            + $"class Wrapper {{ void Method(bool flag) {{ {bodyCode} }} }}";
        var tree = CSharpSyntaxTree.ParseText(classCode);
        var compilation = CSharpCompilation.Create("probe", [tree],
            [TestReferences.Of(typeof(object).Assembly.Location)]);
        _converter.SetSemanticModel(compilation.GetSemanticModel(tree));

        var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().First();
        return _converter.Convert(method.Body!).Trim();
    }

    [Fact]
    public void ADeclaredBaseType_CrossesAsAnAnnotation()
    {
        var js = Convert("Base x = new A(); x = new B();");
        Assert.Contains("let x: Base = new A();", js);
    }

    [Fact]
    public void VarStaysBare_InferenceWasTheAuthorsChoice()
    {
        var js = Convert("var y = new A();");
        Assert.Contains("let y = new A();", js);
        Assert.DoesNotContain("y:", js);
    }

    [Fact]
    public void ADeclaredTypeEqualToTheInitializer_StaysBare()
    {
        // Annotating everything would be noise; the annotation exists for the WIDENING case only.
        var js = Convert("A same = new A();");
        Assert.Contains("let same = new A();", js);
    }

    /// <summary>
    /// A tuple declared with no value starts as its zero (#2652), whose elements TypeScript would type by it: `[0, null]`
    /// refuses the text the second one is given next. A struct's zero is its class, and any other local is written as before.
    /// </summary>
    [Theory]
    [InlineData("(int, string) pair; pair.Item1 = 1; pair.Item2 = \"a\";", "let pair: any = [0, null];")]
    [InlineData("Dot dot; dot.X = 1;", "let dot = Dot.$zero();")]
    [InlineData("int count; count = 1;", "let count = null;")]
    [InlineData("Base held; held = new A();", "let held = null;")]
    [InlineData("System.DateTime day; day = default;", "let day = null;")]
    public void ALocalDeclaredWithNoValue_StartsAsItsZeroOnlyWhereItIsFilledAMemberAtATime(string body, string declared) =>
        Assert.Contains(declared, Convert(body));

    /// <summary>
    /// A local that STARTS as null has nothing for TypeScript to infer from: <c>let path = null</c>
    /// is typed as it goes, and a closure that reads it sees <c>any</c>, which the runtime's own
    /// build refuses. The patch reader resets its paths from a local function, and was the first to
    /// hit it. The declared type crosses, with the null it starts as.
    /// </summary>
    [Theory]
    [InlineData("string? path = null;", "let path: string | null = null;")]
    [InlineData("int? count = null;", "let count: number | null = null;")]
    [InlineData("string? later;", "let later: string | null = null;")]
    [InlineData("Base? found = null;", "let found: Base | null = null;")]
    [InlineData("System.Action? done = null;", "let done: (() => void) | null = null;")]
    [InlineData("System.Action<string, bool>? toggled = null;", "let toggled: ((arg1: string, arg2: boolean) => void) | null = null;")]
    [InlineData("System.Action<int, string, bool>? moved = null;", "let moved: ((arg1: number, arg2: string, arg3: boolean) => void) | null = null;")]
    [InlineData("string plain = null;", "let plain: string | null = null;")]
    [InlineData("System.Collections.Generic.List<string?>? names = null;", "let names: (string | null)[] | null = null;")]
    public void ALocalThatStartsNull_CrossesWithItsDeclaredType(string csharp, string expected)
    {
        Assert.Contains(expected, Convert(csharp));
    }

    /// <summary>
    /// Plain JavaScript carries no annotation, whatever the local: the design host compiles with none
    /// and inlines what eqc writes as one script, so a <c>: T</c> in it is a syntax error that keeps
    /// the preview from loading. A local that starts null was the common case, and a declared base
    /// or an empty list was already written with its annotation there. A type TypeScript spells in
    /// lower case (`string | null`) is one PlainJavaScriptSyntaxTests' pattern does not look for.
    /// </summary>
    [Theory]
    [InlineData("string? path = null;", "let path = null;")]
    [InlineData("Base found = new A();", "let found = new A();")]
    [InlineData("var names = new System.Collections.Generic.List<string>();", "let names = [];")]
    public void APlainJavaScriptLocal_CarriesNoAnnotation(string csharp, string expected)
    {
        _converter.EmitTypeAnnotations(false);
        Assert.Contains(expected, Convert(csharp));
    }

    /// <summary>
    /// A local with no initializer and a type that holds no null is definitely assigned before C#
    /// lets anything read it. Annotated <c>number | null</c>, every read after a branch would be a
    /// possible null to TypeScript, so it stays as it was.
    /// </summary>
    [Fact]
    public void ALocalWithNoStartOfANonNullableType_StaysBare()
    {
        var js = Convert("float x0; if (flag) x0 = 1; else x0 = 2;");
        Assert.Contains("let x0 = null;", js);
    }

    /// <summary>
    /// A local the sections of a switch share is declared in front of them (#2687), apart from its value, so it is
    /// typed as an <c>out var</c> is, by the name its type has and as <c>any</c> where it has none: TypeScript would type it by
    /// the first value it meets, and refuses a <c>let</c> read before one where a lambda names it. One its own section alone names is declared there, as before.
    /// </summary>
    [Theory]
    [InlineData("switch (flag) { case true: int a = 1; break; default: a = 2; break; }", "let a: any;")]
    [InlineData("switch (flag) { case true: Base? a = null; break; default: a = new B(); break; }", "let a!: Base | null;")]
    [InlineData("switch (flag) { case true: Base a = new A(); break; default: a = new B(); break; }", "let a!: Base;")]
    [InlineData("switch (flag) { case true: var a = 1; break; default: a = 2; break; }", "let a: any;")]
    [InlineData("switch (flag) { case true: Dot a; a.X = 1; break; default: a.X = 2; break; }", "= Dot.$zero();")]
    [InlineData("switch (flag) { case true: const int a = 1; break; default: System.Console.Write(a); break; }", "const a = 1;")]
    [InlineData("switch (flag) { case true: int a = 1; System.Console.Write(a); break; default: break; }", "let a = 1;")]
    public void ALocalTheSectionsOfASwitchShare_IsDeclaredInFrontOfThem(string body, string declared) =>
        Assert.Contains(declared, Convert(body));

    [Fact]
    public void ANullableBase_CrossesAsTheUnionItIs()
    {
        var js = Convert("Base? z = flag ? new A() : null;");
        Assert.Contains("let z: Base | null =", js);
    }
}
