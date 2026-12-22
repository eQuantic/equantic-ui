using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// A method group is a delegate made from a method and the receiver C# reads when the delegate is
/// made. The receiver is read once (#619); <c>base.M</c> is the base's method on this object, and
/// <c>super</c> is not a value JavaScript lets anything be passed; and an extension's method lives on
/// the home its call goes to, which the receiver never has as a member (#655).
/// </summary>
public class MethodGroupTests
{
    private const string Types = """
        public class Counter { public int Made; public Counter Make() { Made++; return this; } public int Value() => Made; }
        public class Animal { public virtual string Sound() => "..."; }
        public static class Ext { public static string Twice(this string s) => s + s; public static T Same<T>(this T value) => value; }
        public class Box { public T Echo<T>(T value) => value; }
        """;

    [Fact]
    public void AReceiverThatIsACall_IsReadOnce() =>
        Convert("public class Sample { public object Run() { var c = new Counter(); Func<int> read = c.Make().Value; return read(); } }")
            .Js.Should().Contain("let read = (($0) => $eq.delegates.bound($0, $0.value))(c.make());");

    [Fact]
    public void AReceiverThatIsANameOrThis_IsWrittenWhereItIs() =>
        Convert("public class Sample { public object Run() { var c = new Counter(); Func<int> read = c.Value; "
                + "Func<string> text = this.ToString; return read() + text(); } }")
            .Js.Should().Contain("let read = $eq.delegates.bound(c, c.value);").And.Contain("let text = () => String(this);");

    [Fact]
    public void ABaseGroup_BindsTheBaseMethodToThis()
    {
        var (js, diagnostics) = Convert(
            "public class Dog : Animal { public override string Sound() => \"woof\"; public object Run() { Func<string> quiet = base.Sound; return quiet(); } }");
        js.Should().Contain("let quiet = super.sound.bind(this);").And.NotContain("bind(super)");
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void AnExtensionGroup_BindsItsReceiverOnItsHome_ReadOnce()
    {
        var (js, diagnostics) = Convert(
            "public class Sample { public object Run() { var s = \"ab\"; Func<string> twice = s.Twice; "
            + "Func<string> again = s.Trim().Twice; return twice() + again(); } }");
        js.Should().Contain("let twice = Ext.twice.bind(Ext, s);");
        js.Should().Contain("let again = Ext.twice.bind(Ext, $eq.text.trim(s));");
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void AnExtensionGroupNothingEmits_FailsTheBuild_AsItsCallDoes() =>
        Convert("public class Sample { public object Run() { var list = new System.Collections.Generic.List<int>(); "
                + "Func<System.Collections.Generic.IEnumerable<int>> shuffled = list.Shuffle; return shuffled(); } }")
            .Diagnostics.Should().ContainSingle(d => d.Code == "EQ2004" && d.Message.Contains("'System.Linq.Enumerable.Shuffle'"),
                "the group of a BCL extension whose call has no translation names the member its call names (#839)");

    /// <summary>The group of a BCL extension whose call a strategy translates is that call, over the receiver
    /// it was made with (#839): it was refused, though its lambda translated.</summary>
    [Fact]
    public void AnExtensionGroupACallTranslates_IsThatCall()
    {
        var (js, diagnostics) = Convert("public class Sample { public object Run() { var list = new System.Collections.Generic.List<int>(); "
            + "Func<bool> any = list.Any; return any(); } }");
        diagnostics.Should().BeEmpty();
        // The group is the call the strategy translates (#685), never the receiver's own .any read off it.
        js.Should().NotContain("list.any").And.NotContain("__target.any")
            .And.Contain("$eq.query.any(__target)").And.Contain("list");
    }

    /// <summary>A group of a generic method whose call no strategy lowers by its type argument is written as it was
    /// before #2464: the method bound to its receiver, an app's instance method and an extension of its own.
    /// Only a method a strategy says it lowers so (<c>ILowersByTypeArgument</c>: a read of a theme's value, a lookup
    /// of an inherited one) has its group written as the arrow over its call; admitting every generic group rewrote
    /// these too, with no suite noticing.</summary>
    [Fact]
    public void AGenericGroupNoStrategyLowersByItsTypeArgument_IsTheMethodBoundToItsReceiver()
    {
        var (js, diagnostics) = Convert("public class Sample { public object Run() { var b = new Box(); "
            + "Func<int, int> echo = b.Echo<int>; Func<string, string> inferred = b.Echo; "
            + "var s = \"ab\"; Func<string> same = s.Same; return echo(1) + inferred(\"x\") + same(); } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain("let echo = $eq.delegates.bound(b, b.echo);")
            .And.Contain("let inferred = $eq.delegates.bound(b, b.echo);")
            .And.Contain("let same = Ext.same.bind(Ext, s);");
        js.Should().NotContain("__target", "no group of these is the arrow over its call");
    }

    /// <summary>A delegate built from another is .NET's new delegate over its Invoke: a new function, its
    /// source read once and a null one refused where it is made. It was the source itself, so
    /// <c>new Func&lt;int, int&gt;(f) == f</c> answered true where .NET answers false.</summary>
    [Fact]
    public void ADelegateBuiltFromADelegate_IsANewFunctionOverIt()
    {
        var (js, diagnostics) = Convert("public class Sample { public object Run() { Func<int, int> f = x => x; "
            + "var g = new Func<int, int>(f); return g == f; } }");
        diagnostics.Should().BeEmpty();
        js.Should().NotContain("let g = f;").And.Contain("$eq.delegateTarget(f)");
    }

    private static (string Js, IReadOnlyList<ConversionDiagnostic> Diagnostics) Convert(string source)
    {
        var tree = CSharpSyntaxTree.ParseText("using System;\nusing System.Linq;\n" + source + "\n" + Types);
        var compilation = CSharpCompilation.Create("MethodGroup", [tree], References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        var run = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.Text == "Run");
        return (converter.Convert(run.Body!), converter.Diagnostics.ToList());
    }

    /// <summary>The framework, through the one owner of the test process's references (#549).</summary>
    private static readonly Lazy<MetadataReference[]> References = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(TestReferences.Of)
            .ToArray());
}
