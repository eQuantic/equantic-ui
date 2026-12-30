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
            .Js.Should().Contain("let read = $eq.delegates.bound(c, c.value);").And.Contain("let text = $eq.delegates.of(this, 'string Sample.ToString()', () => () => String(this));");

    [Fact]
    public void ABaseGroup_BindsTheBaseMethodToThis()
    {
        var (js, diagnostics) = Convert(
            "public class Dog : Animal { public override string Sound() => \"woof\"; public object Run() { Func<string> quiet = base.Sound; return quiet(); } }");
        js.Should().Contain("let quiet = $eq.delegates.bound(this, super.sound);").And.NotContain("bind(super)");
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void AnExtensionGroup_BindsItsReceiverOnItsHome_ReadOnce()
    {
        var (js, diagnostics) = Convert(
            "public class Sample { public object Run() { var s = \"ab\"; Func<string> twice = s.Twice; "
            + "Func<string> again = s.Trim().Twice; return twice() + again(); } }");
        js.Should().Contain("let twice = $eq.delegates.of(s, 'string Ext.Twice(string)', ($target) => Ext.twice.bind(Ext, $target));");
        js.Should().Contain("let again = $eq.delegates.of($eq.text.trim(s), 'string Ext.Twice(string)', ($target) => Ext.twice.bind(Ext, $target));");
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
            .And.Contain("let same = $eq.delegates.of(s, 'T Ext.Same<string>(T)', ($target) => Ext.same.bind(Ext, $target));");
        js.Should().NotContain("__target", "no group of these is the arrow over its call");
    }

    /// <summary>A static method is one function however C# names it, so <c>-= Solo.Hear</c> finds what <c>+= Hear</c> added
    /// (#2920): by its class it was a function bound to the class, and bare the class's own.</summary>
    [Fact]
    public void AStaticGroup_IsItsClassesFunction_BareAndByTheClass()
    {
        var (js, diagnostics) = Convert("public class Sample { public static int Pick(int value) => value; "
            + "public object Run() { Func<int, int> bare = Pick; Func<int, int> named = Sample.Pick; return bare == named; } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain("let bare = Sample.pick;").And.Contain("let named = Sample.pick;");
    }

    /// <summary>A handler of an object initializer is written as it is everywhere else (#3327): bound once more, it was
    /// another function at every build, and a call that answered null threw.</summary>
    [Fact]
    public void AHandlerOfAnObjectInitializer_IsWrittenOnce()
    {
        var (js, diagnostics) = Convert("public class Dot { public Action? OnRang { get; set; } } public class Sample { "
            + "public void Hear() { } public Action? Given() => null; "
            + "public object Run() { var one = new Dot { OnRang = Hear }; var two = new Dot { OnRang = Given() }; return one == two; } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain(".onRang = $eq.delegates.bound(this, this.hear)").And.Contain(".onRang = this.given()").And.NotContain(".bind(this)");
    }

    /// <summary>A method no twin carries is told by its .NET signature (#3329): an instance's over its target, a static
    /// one by itself, and two overloads apart. A value is boxed each time, so its delegate is one of its own.</summary>
    [Fact]
    public void AGroupOfDotNets_IsToldByItsSignature()
    {
        var (js, diagnostics) = Convert("public class Sample { public object Run(System.Collections.Generic.List<int> list, TimeSpan span) { "
            + "Action clear = list.Clear; Func<string, int> parse = int.Parse; Func<double, double> one = Math.Round; "
            + "Func<double, int, double> two = Math.Round; Func<string> text = span.ToString; "
            + "return clear == null || parse == null || object.Equals(one, two) || text == null; } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain("$eq.delegates.of($eq.delegateTarget(list), 'void Clear()', (__target) => ")
            .And.Contain("$eq.delegates.ofStatic('int int.Parse(string)', ")
            .And.Contain("$eq.delegates.ofStatic('double System.Math.Round(double)', ")
            .And.Contain("$eq.delegates.ofStatic('double System.Math.Round(double, int)', ")
            .And.Contain("let text = ((__target) => ");
    }

    /// <summary>A mutable value is copied once where the delegate is made, bare and through a name.</summary>
    [Fact]
    public void AStructsGroup_IsBoundToOneCopy()
    {
        var (js, diagnostics) = Convert("public struct Cell { public int Value; public int Read() => Value; } public class Sample { "
            + "public object Run() { var cell = new Cell { Value = 3 }; Func<int> read = cell.Read; return read(); } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain("$0.read.bind($0))(cell.$clone());").And.NotContain("$clone().$clone()");

        var (bare, said) = Convert("public struct Cell { public int Value; public int Read() => Value; "
            + "public Func<int> Run() { return Read; } }");
        said.Should().BeEmpty();
        bare.Should().Contain("$0.read.bind($0))(this.$clone());").And.NotContain("$clone().$clone()");
    }

    /// <summary>In generic code a method of a type argument no text names has a delegate of its own each time: told by the
    /// parameter's name, <c>Empty&lt;int&gt;</c> and <c>Empty&lt;string&gt;</c> would be one.</summary>
    [Fact]
    public void AGroupOfATypeArgumentNoTextNames_IsADelegateOfItsOwn()
    {
        var (js, diagnostics) = Convert("public class Sample { public object Run<T>(System.Collections.Generic.List<T> list) { "
            + "Func<System.Collections.Generic.IEnumerable<T>> none = System.Linq.Enumerable.Empty<T>; Action clear = list.Clear; "
            + "return none == null || clear == null; } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain("let none = () => ").And.Contain("$eq.delegates.of($eq.delegateTarget(list), 'void Clear()', ",
            "a list says its own type, so its method needs no type argument");
    }

    /// <summary>The same group written bare inside its own type is its member, bound where it is an instance's: read as
    /// a type's name it was <c>Pick</c>, which no module declares (#2563).</summary>
    [Fact]
    public void AGenericGroupWrittenBare_IsTheMemberItsPlainNameIs()
    {
        var (js, diagnostics) = Convert("public class Sample { public static T Pick<T>(T value) => value; public T Mine<T>(T value) => value; "
            + "public object Run() { Func<int, int> pick = Pick<int>; Func<int, int> plain = Pick; Func<int, int> mine = Mine<int>; "
            + "return pick(1) + plain(2) + mine(3); } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain("let pick = Sample.pick;")
            .And.Contain("let plain = Sample.pick;")
            .And.Contain("let mine = $eq.delegates.bound(this, this.mine);");
    }

    /// <summary>A record's own <c>Deconstruct</c> has no method on its twin (#2561): its group is a function over what its
    /// call is, which reads the record's members into the caller's variables (#2653).</summary>
    [Fact]
    public void AGroupOfARecordsOwnDeconstruct_ReadsItsMembers_AsItsCallDoes()
    {
        const string parts = "public record Pair(int A, int B); public delegate void Parts(out int a, out int b); ";
        var (group, none) = Convert(parts + "public class Sample { public object Run() { Parts take = new Pair(1, 2).Deconstruct; take(out var a, out _); return a; } }");
        none.Should().BeEmpty();
        group.Should().Contain("$eq.delegates.of(new Pair(1, 2), ").And.Contain("($p1.v = $o.a, $p2.v = $o.b))(__target, A$, B$));").And.NotContain("deconstruct");
        var (js, diagnostics) = Convert(parts + "public class Sample { public object Run() { new Pair(1, 2).Deconstruct(out var a, out _); return a; } }");
        diagnostics.Should().BeEmpty();
        js.Should().Contain("(($o) => (a = $o.a, $o.b))(new Pair(1, 2))").And.NotContain("deconstruct");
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
