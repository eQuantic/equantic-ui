using System.Reflection;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Solution = eQuantic.UI.Compiler.Tests.ReferencedProjects.Solution;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// <c>[ServerOnly]</c> holds wherever C# takes it, or the build refuses it there (#3277). It was honoured on a type and on a
/// type's own member, and passed over on a local function, on a lambda, on the accessor of an interface's event and on what
/// overrides a marked method: the code crossed, and nothing was said.
/// </summary>
public sealed class AServerOnlyMarkWhereverItIsWrittenTests
{
    private const string Head = "using System; using eQuantic.UI.Primitives; using eQuantic.UI.Components; using static eQuantic.UI.Components.UI; "
        + "using Keep = eQuantic.UI.Primitives.ServerOnlyAttribute;";

    private const string Build = "public override VisualNode Build(ComponentContext context) => Text(\"drawn\", TypeRole.BodyM);";

    /// <summary>What a union asks of .NET 11, which an app on .NET 10 declares.</summary>
    private const string Unions = "namespace System.Runtime.CompilerServices { public interface IUnion { object? Value { get; } } public sealed class UnionAttribute : Attribute; }";

    /// <summary>What each place is told: nothing, since the code it marks stays, or the refusal. A component's class is the one place the
    /// mark means nothing, as the attribute says: a component always ships.</summary>
    private const string Stays = "", Refused = "EQ2019", NotCSharps = "C# takes no mark there", Ships = "crosses";

    /// <summary>A place an attribute can be written in, by the node of C#'s syntax that holds it.</summary>
    /// <param name="Node">The node.</param>
    /// <param name="Source">It, marked. The code under the mark says "kept".</param>
    /// <param name="Use">What the page does to be given the code around it.</param>
    /// <param name="Answer">What the build answers.</param>
    /// <param name="OfItsMethods">What it answers of a mark on the methods C# writes for it, where that is another.</param>
    private sealed record Place(Type Node, string Source, string Use, string Answer, string? OfItsMethods = null);

    private static readonly Place[] Places =
    [
        new(typeof(ClassDeclarationSyntax), "[ServerOnly] public class In { public string Of() => \"kept\"; } public class Store { public int N => 1; }", "new Store().N", Stays),
        new(typeof(ClassDeclarationSyntax), $"[ServerOnly] public class Store : StatelessComponent {{ {Build.Replace("drawn", "kept")} }}", "new Store()", Ships),
        new(typeof(StructDeclarationSyntax), "[ServerOnly] public struct In { public string Of() => \"kept\"; } public class Store { public int N => 1; }", "new Store().N", Stays),
        new(typeof(RecordDeclarationSyntax), "[ServerOnly] public record In(int A) { public string Of() => \"kept\"; } public class Store { public int N => 1; }", "new Store().N", Stays),
        new(typeof(RecordDeclarationSyntax), "[ServerOnly] public record struct In(int A) { public string Of() => \"kept\"; } public class Store { public int N => 1; }", "new Store().N", Stays),
        new(typeof(UnionDeclarationSyntax), "[ServerOnly] public union In(int, string) { public string Of() => \"kept\"; } public class Store { public int N => 1; }", "new Store().N", Stays),
        new(typeof(MethodDeclarationSyntax), "public class Store { public int N => 1; [ServerOnly] public string Of() => \"kept\"; }", "new Store().N", Stays),
        new(typeof(MethodDeclarationSyntax), "public static class Store { extension(int n) { public int N => n; [ServerOnly] public string Of() => \"kept\"; } }", "1.N", Stays),
        new(typeof(OperatorDeclarationSyntax), "public class Store { public int N => 1; [ServerOnly] public static string operator +(Store a, int b) => \"kept\"; }", "new Store().N", Stays),
        new(typeof(ConversionOperatorDeclarationSyntax), "public class Store { public int N => 1; [ServerOnly] public static explicit operator string(Store a) => \"kept\"; }", "new Store().N", Stays),
        new(typeof(DestructorDeclarationSyntax), "public class Store { public int N => 1; [ServerOnly] ~Store() => _ = \"kept\"; }", "new Store().N", Stays),
        new(typeof(AccessorDeclarationSyntax), "public class Store { public int N => 1; public event Action On { [ServerOnly] add => _ = \"kept\"; [ServerOnly] remove => _ = \"kept\"; } }", "new Store().N", Stays),
        new(typeof(AccessorDeclarationSyntax), "public class Store { public int N => 1; public string Of { [ServerOnly] get => \"kept\"; } }", "new Store().N", Refused),
        new(typeof(AccessorDeclarationSyntax), "public class Store { public int N => 1; public string this[int n] { [ServerOnly] get => \"kept\"; } }", "new Store().N", Refused),
        new(typeof(EventFieldDeclarationSyntax), "public class Store { public int N => 1; [ServerOnly] public event Action? On; public void Go() => On?.Invoke(); }", "new Store().N", NotCSharps, OfItsMethods: Stays),
        new(typeof(LocalFunctionStatementSyntax), "public class Store { public string N() { [ServerOnly] static string Of() => \"kept\"; return Of(); } }", "new Store().N()", Refused),
        new(typeof(ParenthesizedLambdaExpressionSyntax), "public class Store { public string N() { var of = [ServerOnly] () => \"kept\"; return of(); } }", "new Store().N()", Refused),
        new(typeof(SimpleLambdaExpressionSyntax), "public class Store { public string N() { Func<int, string> of = [ServerOnly] n => \"kept\"; return of(1); } }", "new Store().N()", NotCSharps),

        new(typeof(InterfaceDeclarationSyntax), "[ServerOnly] public interface Store { }", "1", NotCSharps),
        new(typeof(EnumDeclarationSyntax), "[ServerOnly] public enum Store { A }", "1", NotCSharps),
        new(typeof(EnumMemberDeclarationSyntax), "public enum Store { [ServerOnly] A }", "1", NotCSharps),
        new(typeof(DelegateDeclarationSyntax), "[ServerOnly] public delegate void Store();", "1", NotCSharps),
        new(typeof(ConstructorDeclarationSyntax), "public class Store { [ServerOnly] public Store() { } }", "1", NotCSharps),
        new(typeof(FieldDeclarationSyntax), "public class Store { [ServerOnly] public int N; }", "1", NotCSharps),
        new(typeof(PropertyDeclarationSyntax), "public class Store { [ServerOnly] public int N => 1; }", "1", NotCSharps),
        new(typeof(IndexerDeclarationSyntax), "public class Store { [ServerOnly] public int this[int n] => 1; }", "1", NotCSharps),
        new(typeof(EventDeclarationSyntax), "public class Store { [ServerOnly] public event Action On { add { } remove { } } }", "1", NotCSharps),
        new(typeof(ParameterSyntax), "public class Store { public int Of([ServerOnly] int n) => n; }", "1", NotCSharps),
        new(typeof(TypeParameterSyntax), "public class Store<[ServerOnly] T> { }", "1", NotCSharps),
        new(typeof(ExtensionBlockDeclarationSyntax), "public static class Store { [ServerOnly] extension(int n) { } }", "1", NotCSharps),
        new(typeof(NamespaceDeclarationSyntax), "[ServerOnly] namespace Model { }", "1", NotCSharps),
        new(typeof(FileScopedNamespaceDeclarationSyntax), "[ServerOnly] namespace Model;", "1", NotCSharps),
        new(typeof(CompilationUnitSyntax), "[assembly: ServerOnly]", "1", NotCSharps),
    ];

    /// <summary>
    /// The places are C#'s own: every node that holds an attribute list, by reflection, has a row, and each row is compiled with
    /// the mark on the node itself and on its method (<c>[method: ServerOnly]</c>). One C# takes has an answer here, and one it
    /// starts to take, or a node a new version brings, fails until it has one.
    /// </summary>
    [Fact]
    public void EveryPlaceCSharpTakesTheMark_KeepsItsCode_OrIsRefused()
    {
        typeof(ServerOnlyAttribute).GetCustomAttribute<AttributeUsageAttribute>()!.ValidOn
            .Should().Be(AttributeTargets.Method | AttributeTargets.Class | AttributeTargets.Struct, "a place the attribute is given is one this test has to ask");
        Places.Select(place => place.Node).Distinct().Should().BeEquivalentTo(NodesThatHoldAttributes());

        var said = new List<string>();
        foreach (var (node, source, use, answer, ofItsMethods) in Places)
        {
            IsTakenByCSharp(source.Replace("[ServerOnly]", "").Replace("[assembly: ServerOnly]", "")).Should().BeTrue($"what C# refuses of a row is the mark: {source}");
            foreach (var target in new[] { "[ServerOnly]", "[Keep]", "[method: ServerOnly]" })
            {
                var marked = source.Replace("[ServerOnly]", target);
                var got = IsTakenByCSharp(marked) ? AnswerOf(marked, use) : NotCSharps;
                var expected = target.StartsWith("[method") ? ofItsMethods ?? (got == NotCSharps ? got : answer) : answer;
                if (got != expected)
                    said.Add($"{node.Name} {target}: {(got.Length == 0 ? "stays" : got)}, in {source}");
            }
        }
        string.Join("\n", said).Should().BeEmpty();
    }

    /// <summary>
    /// What a method answers hands it the mark, an interface's or a base class's, whichever form C# writes it in and wherever the
    /// contract was compiled. The body is in no module, and what calls it from the page is told.
    /// </summary>
    /// <param name="contract">What marks the method.</param>
    /// <param name="store">What the app writes to answer it, whose code says "kept".</param>
    /// <param name="use">How a page calls it, over a <c>s</c>, which is a <c>Store</c>.</param>
    [Theory]
    [InlineData("public interface IStore { [ServerOnly] void Of(); }", "public class Store : IStore { public void Of() => _ = \"kept\"; }", "s.Of()")]
    [InlineData("public interface IStore { [ServerOnly] void Of(); }", "public class Store : IStore { void IStore.Of() => _ = \"kept\"; }", "((IStore)s).Of()")]
    [InlineData("public interface IStore { [ServerOnly] void Of(); }", "public class Shelf { public void Of() => _ = \"kept\"; } public class Store : Shelf, IStore;", "s.Of()")]
    [InlineData("public interface IStore { [ServerOnly] void Of(); }", "public interface ITwo : IStore { void IStore.Of() => _ = \"kept\"; } public class Store : ITwo;", "((IStore)s).Of()")]
    [InlineData("public interface IStore { [ServerOnly] static abstract string Of(); }", "public class Store : IStore { public static string Of() => \"kept\"; }", "Store.Of()")]
    [InlineData("public interface IStore { [ServerOnly] static abstract string Of(); }", "public class Store : IStore { static string IStore.Of() => \"kept\"; }", null)]
    [InlineData("public interface IStore<T> where T : IStore<T> { [ServerOnly] static abstract string operator +(T a, int b); }", "public class Store : IStore<Store> { public static string operator +(Store a, int b) => \"kept\"; }", "_ = s + 1")]
    [InlineData("public interface IStore<T> where T : IStore<T> { [ServerOnly] static abstract explicit operator string(T a); }", "public class Store : IStore<Store> { public static explicit operator string(Store a) => \"kept\"; }", "_ = (string)s")]
    [InlineData("public interface IStore<T> where T : IStore<T> { [ServerOnly] static abstract string operator +(T a, int b); }", "public class Store : IStore<Store> { static string IStore<Store>.operator +(Store a, int b) => \"kept\"; }", null)]
    [InlineData("public interface IStore<T> where T : IStore<T> { [ServerOnly] static abstract explicit operator string(T a); }", "public class Store : IStore<Store> { static explicit IStore<Store>.operator string(Store a) => \"kept\"; }", null)]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public class Store : IStore { public event Action On { add => _ = \"kept\"; remove => _ = \"kept\"; } }", "s.On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public class Store : IStore { public event Action On { add => _ = \"kept\"; remove => _ = \"kept\"; } }", "((IStore)s).On -= null")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public record Store : IStore { event Action IStore.On { add => _ = \"kept\"; remove => _ = \"kept\"; } }", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public class Store : IStore { public event Action? On; public void Go() => On?.Invoke(); }", "s.On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public interface ITwo : IStore { event Action IStore.On { add => _ = \"kept\"; remove => _ = \"kept\"; } } public class Store : ITwo;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public interface ITwo : IStore { event Action IStore.On { add => Help(); remove => Help(); } private void Help() => _ = \"kept\"; } public record Store : ITwo;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public interface ITwo : IStore { event Action IStore.On { add => Help(); remove => Help(); } private void Help() => System.IO.File.Delete(\"kept\"); } public class Store : ITwo;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; }", "public interface ITwo<X> : IStore { event Action IStore.On { add => Help(); remove => Help(); } static void Help() => _ = \"kept\"; } public class Store : ITwo<int>;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { event Action On { [ServerOnly] add { } remove { } } }", "public interface ITwo : IStore { event Action IStore.On { add => Help(); remove { } } private void Help() => _ = \"kept\"; } public class Store : ITwo;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { event Action On { [ServerOnly] add { } remove { } } }", "public interface ITwo<X> : IStore { event Action IStore.On { add => Help(); remove { } } static void Help() => _ = \"kept\"; } public class Store : ITwo<int>;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; } public interface ITwo : IStore { event Action IStore.On { add => _ = \"kept\"; remove => _ = \"kept\"; } }", "public class Store : ITwo;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { event Action On { [ServerOnly] add => _ = \"kept\"; [ServerOnly] remove => _ = \"kept\"; } }", "public class Store : IStore;", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { event Action On { [ServerOnly] add { } remove { } } }", "public class Store : IStore { public event Action On { add => _ = \"kept\"; remove { } } }", "s.On += () => { }")]
    [InlineData("public interface IStore { event Action On; }", "public class Store : IStore { [method: ServerOnly] public event Action? On; public void Go() => On?.Invoke(); }", "((IStore)s).On += () => { }")]
    [InlineData("public interface IStore { [method: ServerOnly] event Action On; } public interface IOther { event Action On; }", "public class Store : IStore, IOther { public event Action? On; public void Go() => On?.Invoke(); }", "((IOther)s).On += () => { }")]
    [InlineData("public interface IStore { [ServerOnly] void Of(); } public interface IOther { void Of(); }", "public class Store : IStore, IOther { public void Of() => _ = \"kept\"; }", "((IOther)s).Of()")]
    [InlineData("public abstract class IStore { [ServerOnly] public abstract void Of(); }", "public class Store : IStore { public override void Of() => _ = \"kept\"; }", "s.Of()")]
    [InlineData("public abstract class IStore { [ServerOnly] protected virtual void Of() { } }", "public class Store : IStore { protected override void Of() => _ = \"kept\"; }", null)]
    [InlineData("public abstract class IStore { [ServerOnly] public virtual void Of() { } }", "public class Shelf : IStore { public override void Of() { } } public class Store : Shelf { public sealed override void Of() => _ = \"kept\"; }", "s.Of()")]
    [InlineData("public abstract class IStore { [ServerOnly] public virtual T Of<T>(T n) => n; }", "public class Store : IStore { public override T Of<T>(T n) { _ = \"kept\"; return n; } }", "s.Of(1)")]
    [InlineData("public abstract class IStore { [method: ServerOnly] public abstract event Action On; }", "public class Store : IStore { public override event Action On { add => _ = \"kept\"; remove => _ = \"kept\"; } }", "s.On += () => { }")]
    [InlineData("public abstract class IStore { [method: ServerOnly] public abstract event Action? On; }", "public class Store : IStore { public override event Action? On; public void Go() => On?.Invoke(); }", "s.On += () => { }")]
    [InlineData("public abstract class Line { public abstract void Of(); }", "public interface IStore { [ServerOnly] void Of(); } public abstract class Mid : Line, IStore; public class Store : Mid { public override void Of() => _ = \"kept\"; }", "s.Of()")]
    [InlineData("public interface IStore { [ServerOnly] void Of(); }", "public abstract class Line { public virtual void Of() { } } public class Mid : Line, IStore; public class Store : Mid { public override void Of() => _ = \"kept\"; }", "s.Of()")]
    [InlineData("public abstract class Line { public abstract event Action On; }", "public interface IStore { [method: ServerOnly] event Action On; } public abstract class Mid : Line, IStore; public class Store : Mid { public override event Action On { add => _ = \"kept\"; remove => _ = \"kept\"; } }", "s.On += () => { }")]
    [InlineData("public abstract class Line { public abstract void Of(); } public interface IStore { [ServerOnly] void Of(); } public abstract class Mid : Line, IStore;", "public class Shelf : Mid { public override void Of() { } } public class Store : Shelf { public sealed override void Of() => _ = \"kept\"; }", "s.Of()")]
    [InlineData("public abstract class Line { public abstract event Action On; } public interface IStore { [method: ServerOnly] event Action On; } public abstract class Mid : Line, IStore;", "public class Store : Mid { public override event Action On { add => _ = \"kept\"; remove => _ = \"kept\"; } }", "s.On += () => { }")]
    [InlineData("public abstract class Line { public abstract void Of(); } public interface IStore { [ServerOnly] void Of(); } public interface IOther { void Of(); } public abstract class Mid : Line, IStore, IOther;", "public class Store : Mid { public override void Of() => _ = \"kept\"; }", "((IOther)s).Of()")]
    [InlineData("public abstract class Line { public abstract void Of(); } public interface IStore { [ServerOnly] void Of(); } public abstract class Mid : Line, IStore;", "public class Store : Mid { public override void Of() => _ = \"kept\"; }", "((Line)s).Of()")]
    [InlineData("public interface IStore { [ServerOnly] void Of(); }", "public class Shelf { public virtual void Of() => _ = \"kept\"; } public class Store : Shelf, IStore { public override void Of() => base.Of(); }", "s.Of()")]
    public void AMarkAContractHandsOn_KeepsWhatAnswersIt(string contract, string store, string? use)
    {
        var said = new List<string>();
        // A class over one of a compiled package has no module at all (EQ2004). The contract may be read from another project than
        // the class that answers it, and than the base both have.
        foreach (var where in contract.Contains("class ") ? new[] { "app", "project" } : ["app", "project", "package"])
        {
            var one = Over("public object Go() => new Store();");
            using (one)
            {
                var built = one.Build();
                if (built.Failed || built.Modules.Any(module => built.Module(module)!.Contains("kept")))
                    said.Add($"of the {where}, {(built.Failed ? built.Errors : "it crosses")}");
            }
            if (use is null) continue;
            using var called = Over($"public void Go(Store s) => {use};");
            var told = Told(called.Build());
            if (told.Count != 1 || !told[0].Contains("Home.cs(5,") || !told[0].Contains("EQ2010"))
                said.Add($"of the {where}, the call is told {(told.Count == 0 ? "nothing" : string.Join(" and ", told))}");

            Solution Over(string members)
            {
                var held = ("Model/Contract.cs", $"{Head}\nnamespace Held;\n{contract}");
                (string, string)[] files = [("Model/Store.cs", $"{Head}\nusing Held;\nnamespace App.Model;\n{store}"),
                    ("Screens/Home.cs", $"{Head}\nusing App.Model;\nusing Held;\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent {{ {members} {Build} }}")];
                return where switch
                {
                    "app" => new Solution().App("App", files: [held, .. files]),
                    "project" => new Solution().Library("Pack", files: held).App("App", references: ["Pack"], files: files),
                    _ => new Solution().Package("Pack", held).WithTheSdk("Pack").App("App", references: ["Pack"], files: files),
                };
            }
        }
        string.Join("\n", said).Should().BeEmpty();
    }

    /// <summary>
    /// A type may take a contract that a base of another project answers, without a word of it. That project is built with nothing of
    /// the app's, so its module holds the code, and the app's type is refused where it takes the contract: once, and not where the
    /// base keeps its own or the type answers for itself (#3277).
    /// </summary>
    [Theory]
    [InlineData("public class Shelf { public void Of() => _ = \"kept\"; }", "public class Store : Shelf, IStore;", "'Shelf.Of()' answers it from the project Pack")]
    [InlineData("public class Shelf { public void Of() => _ = \"kept\"; }", "public class Store : Shelf, IStore; public class Kin : Store;", "'Shelf.Of()' answers it from the project Pack")]
    [InlineData("public class Line { public virtual void Of() { } } public class Shelf : Line { public override void Of() => _ = \"kept\"; }", "public class Store : Shelf, IStore;", "'Shelf.Of()' answers it from the project Pack")]
    [InlineData("public class Shelf { [ServerOnly] public void Of() => _ = \"kept\"; }", "public class Store : Shelf, IStore;", null)]
    [InlineData("public class Shelf { public void Of() => _ = \"theirs\"; }", "public class Store : Shelf, IStore { void IStore.Of() => _ = \"kept\"; }", null)]
    [InlineData("public class Shelf { public virtual void Of() => _ = \"theirs\"; }", "public class Store : Shelf, IStore { public override void Of() => _ = \"kept\"; }", null)]
    [InlineData("public abstract class Shelf { public abstract void Of(); }", "public abstract class Mid : Shelf, IStore; public class Store : Mid { public override void Of() => _ = \"kept\"; }", null)]
    [InlineData("public class Shelf;", "public interface ISay { [ServerOnly] string ToString(); } public class Store : Shelf, ISay;", null)]
    [InlineData("public class Shelf : StatelessComponent { public override VisualNode Build(ComponentContext c) => Text(\"base\", TypeRole.BodyM); [ServerAction] public async System.Threading.Tasks.Task Load() { await System.Threading.Tasks.Task.Yield(); _ = \"kept\"; } }",
        "public interface ILoad { [ServerOnly] System.Threading.Tasks.Task Load(); } public class Store : Shelf, ILoad;", null)]
    public void AContractAnotherProjectAnswers_IsRefusedWhereItIsTaken(string held, string store, string? says)
    {
        using var solution = new Solution().Library("Pack", files: ("Model/Shelf.cs", $"{Head}\nnamespace Held;\n{held}"))
            .App("App", references: ["Pack"], files: [
                ("Model/IStore.cs", $"{Head}\nnamespace App.Model;\npublic interface IStore {{ [ServerOnly] void Of(); }}"),
                ("Model/Store.cs", $"{Head}\nusing Held;\nnamespace App.Model;\n{store}"),
                ("Screens/Home.cs", $"{Head}\nusing App.Model;\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent {{ public object Go() => new Store(); {(store.Contains("class Kin") ? "public object Kin() => new Kin();" : "")} {Build} }}")]);

        var built = solution.Build();

        if (says is null)
        {
            built.Failed.Should().BeFalse(built.Errors);
            string.Join("\n", built.Modules.Select(module => built.Module(module))).Should().Contain("class Store").And.NotContain("kept");
        }
        else Told(built).Should().ContainSingle().Which.Should().Contain("Store.cs(4,14): error EQ2019: 'Store' takes 'IStore.Of()'").And.Contain(says);
    }

    /// <summary>
    /// The refusal of a contract another project answers stands where the type takes it, whichever half of a partial one does, is told
    /// once of an event's two accessors, and says what can be written: a property's accessor and a <c>Build</c> take no mark (#3277).
    /// </summary>
    /// <param name="held">What the other project declares.</param>
    /// <param name="contract">What the app's contract asks.</param>
    /// <param name="store">The app's type, each half in a file of its own.</param>
    /// <param name="says">The one refusal.</param>
    [Theory]
    [InlineData("class Shelf { public void Of() { } }", "[ServerOnly] void Of();", new[] { "partial class Store : Shelf, IStore;", "partial class Store { public int N => 1; }" }, "Store0.cs(4,22): error EQ2019: 'Store' takes 'IStore.Of()'")]
    [InlineData("class Shelf { public void Of() { } }", "[ServerOnly] void Of();", new[] { "partial class Store { public int N => 1; }", "partial class Store : Shelf, IStore;" }, "Store1.cs(4,22): error EQ2019: 'Store' takes 'IStore.Of()'")]
    [InlineData("class Shelf { public void Of() { } }", "[ServerOnly] void Of();", new[] { "partial class Store : Shelf;", "partial class Store : IStore { public int N => 1; }" }, "Store1.cs(4,22): error EQ2019: 'Store' takes 'IStore.Of()'")]
    [InlineData("class Shelf { public void Of() { } }", "[ServerOnly] void Of();", new[] { "partial class Store : IStore { public int N => 1; }", "partial class Store : Shelf;" }, "Store0.cs(4,22): error EQ2019: 'Store' takes 'IStore.Of()'")]
    [InlineData("record Shelf { public void Of() { } }", "[ServerOnly] void Of();", new[] { "partial record Store : Shelf, IStore;", "partial record Store { public int N => 1; }" }, "Store0.cs(4,23): error EQ2019: 'Store' takes 'IStore.Of()'")]
    [InlineData("class Shelf : StatelessComponent { public void Of() { } @Build }", "[ServerOnly] void Of();", new[] { "partial class Store : Shelf, IStore;", "partial class Store { public int N => 1; }" }, "Store0.cs(4,22): error EQ2019: 'Store' takes 'IStore.Of()'")]
    [InlineData("class Shelf : StatelessComponent { public void Of() { } @Build }", "[ServerOnly] void Of();", new[] { "partial class Store { public int N => 1; }", "partial class Store : Shelf, IStore;" }, "Store1.cs(4,22): error EQ2019: 'Store' takes 'IStore.Of()'")]
    [InlineData("class Shelf { public event Action? On; public void Go() => On?.Invoke(); }", "[method: ServerOnly] event Action? On;", new[] { "class Store : Shelf, IStore;" }, "'Store' takes 'IStore.On', which is marked [ServerOnly], and 'Shelf.On' answers it from the project Pack")]
    [InlineData("class Shelf { public string N => \"theirs\"; }", "string N { [ServerOnly] get; }", new[] { "class Store : Shelf, IStore;" }, "IStore.cs(3,51): error EQ2019")]
    [InlineData("class Shelf : StatelessComponent { @Build }", "[ServerOnly] VisualNode Build(ComponentContext context);", new[] { "class Store : Shelf, IStore;" },
        "Take the mark off 'IStore.Build(ComponentContext)', or answer it in 'Store' with an explicit implementation.")]
    [InlineData("class Shelf { public virtual void Of() { } }", "[ServerOnly] void Of();", new[] { "abstract class Store : Shelf, IStore;", "class Kin : Store { public override void Of() { } }" },
        "or answer 'IStore.Of()' in 'Store' itself, with an abstract override where its heirs hold the code.")]
    public void AContractAnotherProjectAnswers_IsToldOnceWhereItIsTaken(string held, string contract, string[] store, string says)
    {
        using var solution = new Solution().Library("Pack", files: ("Model/Shelf.cs", $"{Head}\nnamespace Held;\npublic {held.Replace("@Build", Build)}"))
            .App("App", references: ["Pack"], files: [
                ("Model/IStore.cs", $"{Head}\nnamespace App.Model;\npublic interface IStore {{ {contract} }}"),
                .. store.Select((half, at) => ($"Model/Store{at}.cs", $"{Head}\nusing Held;\nnamespace App.Model;\npublic {half}")),
                ("Screens/Home.cs", $"{Head}\nusing App.Model;\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent {{ public object Go() => new {(store[^1].Contains("Kin") ? "Kin" : "Store")}(); {Build} }}")]);

        Told(solution.Build()).Should().ContainSingle().Which.Should().Contain("error EQ2019").And.Contain(says);
    }

    /// <summary>One mark that several components are handed is one thing to mend, and is told once. A second mark one of them is handed
    /// is another, and is told in the same build.</summary>
    [Theory]
    [InlineData("public class Store : StatelessComponent, IDraw { @ } public class Other : StatelessComponent, IDraw { @ }", 1)]
    [InlineData("public class Store : StatelessComponent, IDraw { @ } public class Other : StatelessComponent, IDraw, ITwo { @ }", 2)]
    [InlineData("public class Store : StatelessComponent { [ServerOnly] @ } public class Other : Store { @ }", 1)]
    [InlineData("public class Store : StatelessComponent { [ServerOnly] @ } public class Other : Store, IDraw { @ }", 2)]
    public void AMarkOfSeveralComponents_IsToldOnce_AndASecondMarkBesideIt(string components, int marks)
    {
        using var solution = App("public interface IDraw { [ServerOnly] VisualNode Build(ComponentContext c); } public interface ITwo { [ServerOnly] VisualNode Build(ComponentContext c); } "
            + components.Replace("@", "public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM);"), "public object Go() => new Store(); public object Again() => new Other();");

        Told(solution.Build()).Should().HaveCount(marks).And.OnlyContain(line => line.Contains("error EQ2019"));
    }

    /// <summary>
    /// A component's <c>Build</c> and an element's <c>Render</c> are what the browser draws it with, so neither can stay: a mark on
    /// one, or handed to it, is refused once, where the method is, and where a base marks its own, there.
    /// </summary>
    /// <param name="drawn">The component, whose <c>Build</c> says "kept".</param>
    /// <param name="line">The line it is told at.</param>
    /// <param name="says">What tells where the mark is.</param>
    [Theory]
    [InlineData("public class Store : StatelessComponent\n{ [ServerOnly] public override VisualNode Build(ComponentContext c) { return Text(\"kept\", TypeRole.BodyM); } }", 3, "'Store.Build(ComponentContext)' is marked")]
    [InlineData("public class Store : StatefulComponent\n{ [Keep] public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "'Store.Build(ComponentContext)' is marked")]
    [InlineData("public interface IDraw { [ServerOnly] VisualNode Build(ComponentContext c); } public class Store : StatelessComponent, IDraw\n{ public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "answers 'IDraw.Build(ComponentContext)', which is marked")]
    [InlineData("public abstract class Shelf : StatelessComponent\n{ [ServerOnly] public abstract override VisualNode Build(ComponentContext c); }\npublic class Store : Shelf { public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "'Shelf.Build(ComponentContext)' is marked")]
    [InlineData("public interface IDraw { [ServerOnly] VisualNode Build(ComponentContext c); } public abstract class Shelf : StatelessComponent, IDraw; public class Store : Shelf\n{ public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "answers 'IDraw.Build(ComponentContext)', which is marked")]
    [InlineData("public interface IDraw { [ServerOnly] VisualNode Build(ComponentContext c); } public class Shelf : StatelessComponent, IDraw\n{ public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }\npublic class Store : Shelf { public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "answers 'IDraw.Build(ComponentContext)', which is marked")]
    [InlineData("public interface IDraw { [ServerOnly] VisualNode Build(ComponentContext c); } public interface ITwo { [ServerOnly] VisualNode Build(ComponentContext c); } public class Store : StatelessComponent, IDraw, ITwo\n{ public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "answers 'IDraw.Build(ComponentContext)' and 'ITwo.Build(ComponentContext)', which")]
    [InlineData("public interface IDraw { [ServerOnly] VisualNode Build(ComponentContext c); } public class Store : StatelessComponent, IDraw\n{ [ServerOnly] public override VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "is marked [ServerOnly] and answers 'IDraw.Build(ComponentContext)', which is marked too")]
    [InlineData("public partial class Store : StatelessComponent\n{ [ServerOnly] public override partial VisualNode Build(ComponentContext c);\npublic override partial VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }", 3, "'Store.Build(ComponentContext)' is marked")]
    [InlineData("public class Store : eQuantic.UI.Web.HtmlElement\n{ [ServerOnly] public override eQuantic.UI.Web.HtmlNode Render() { return new() { Tag = \"kept\" }; } }", 3, "'Store.Render()' is marked")]
    public void WhatAComponentDrawsItselfWith_IsRefusedWhereItIsWritten(string drawn, int line, string says)
    {
        using var solution = App(drawn, "public object Go() => new Store();");

        var told = Told(solution.Build()).Should().ContainSingle().Subject;

        told.Should().Contain($"Store.cs({line},").And.Contain("error EQ2019").And.Contain(says);
    }

    /// <summary>
    /// A method that is called <c>Build</c> and is not what the browser draws with stays as any other does. It took the place of the
    /// <c>Build</c> the component inherits, with its code, or left the component it is written beside with none (#3277).
    /// </summary>
    [Theory]
    [InlineData("public class Store : Shelf { [ServerOnly] public string Build(int n) => \"kept\"; }")]
    [InlineData("public class Store : Shelf { [ServerOnly] public new VisualNode Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }")]
    [InlineData("public class Store : Shelf, IDraw { VisualNode IDraw.Build(ComponentContext c) => Text(\"kept\", TypeRole.BodyM); }")]
    [InlineData("public class Store : Shelf { [ServerOnly] public string Build(int n) { [ServerOnly] static string Of() => \"kept\"; return Of() + System.IO.File.ReadAllText(\"kept\"); } }")]
    [InlineData("public class Store : Mid { [ServerOnly] public override string Build(int n) => \"kept\"; } public class Mid : Shelf { [ServerOnly] public virtual string Build(int n) => \"kept\"; }")]
    [InlineData("public abstract class Mid : StatelessComponent { [ServerOnly] public string Build(int n) => \"kept\"; } public class Store : Mid { public override VisualNode Build(ComponentContext c) => Text(\"base\", TypeRole.BodyM); }")]
    [InlineData("public class Store : StatelessComponent { [ServerOnly] public string Build(int n) => \"kept\"; public override VisualNode Build(ComponentContext c) => Text(\"base\", TypeRole.BodyM); }")]
    public void AMethodCalledBuild_IsNotWhatTheComponentDraws(string store)
    {
        using var solution = App("public interface IDraw { [ServerOnly] VisualNode Build(ComponentContext c); } "
            + $"public class Shelf : StatelessComponent {{ public override VisualNode Build(ComponentContext c) => Text(\"base\", TypeRole.BodyM); }} {store}", "public object Go() => new Store();");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        string.Join("\n", built.Modules.Select(module => built.Module(module))).Should().Contain("class Store").And.Contain("'base'")
            .And.NotContain("kept").And.NotContain("Build method not implemented", "a component whose module holds no Build of its own draws with the one it inherits");
    }

    /// <summary>
    /// A member that C# lets a component override has a road of its own through the compiler, or may come to have one, so each of
    /// the framework's is overridden with the mark: its code is in no module, or the build fails.
    /// </summary>
    [Fact]
    public void EveryMethodAComponentOverrides_KeepsItsCode_OrIsRefused()
    {
        var read = CSharpCompilation.Create("Bases", references: ReferencesOfAnApp());
        var asWritten = SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
        var asked = 0;
        var said = new List<string>();
        foreach (var name in new[] { "eQuantic.UI.Primitives.StatelessComponent", "eQuantic.UI.Primitives.StatefulComponent", "eQuantic.UI.Web.HtmlElement" })
        {
            var methods = new Dictionary<string, IMethodSymbol>();
            for (var at = read.GetTypeByMetadataName(name)!; at is not null; at = at.BaseType)
                foreach (var method in at.GetMembers().OfType<IMethodSymbol>())
                    methods.TryAdd($"{method.Name}/{string.Join(",", method.Parameters.Select(parameter => parameter.Type.ToDisplayString(asWritten)))}", method);
            foreach (var method in methods.Values.Where(method => method is { MethodKind: MethodKind.Ordinary, IsSealed: false } && (method.IsVirtual || method.IsAbstract || method.IsOverride)
                && method.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            {
                var body = "=> throw new InvalidOperationException(\"kept\");";
                var written = $"[ServerOnly] {(method.DeclaredAccessibility == Accessibility.Public ? "public" : "protected")} override {(method.ReturnsVoid ? "void" : method.ReturnType.ToDisplayString(asWritten))} "
                    + $"{method.Name}{(method.IsGenericMethod ? $"<{string.Join(", ", method.TypeParameters.Select(parameter => parameter.Name))}>" : "")}"
                    + $"({string.Join(", ", method.Parameters.Select(parameter => $"{parameter.Type.ToDisplayString(asWritten)} {parameter.Name}"))}) {body}";
                var draws = name.EndsWith("HtmlElement") ? "public override eQuantic.UI.Web.HtmlNode Render() => new() { Tag = \"p\" };" : Build;
                var answer = AnswerOf($"public class Store : {name} {{ {written} {(method.Name is "Build" or "Render" ? "" : draws)} }}", "new Store()");
                asked++;
                if (answer != (method.Name is "Build" or "Render" ? Refused : method.Name is "ToString" or "Equals" or "GetHashCode" ? "EQ2010" : Stays))
                    said.Add($"{name}.{method.Name}: {(answer.Length == 0 ? "stays" : answer)}");
            }
        }
        string.Join("\n", said).Should().BeEmpty();
        asked.Should().BeGreaterThan(12, "each base has its own to override");
    }

    /// <summary>What no body answers is asked too: an abstract method is kept where its own type takes the contract, though no type
    /// here writes it, and is anyone's where only a type below does (#3277).</summary>
    [Theory]
    [InlineData("public abstract class Store : IStore { public abstract void Of(); }", "EQ2010")]
    [InlineData("public abstract class Store { public abstract void Of(); } public abstract class Mid : Store, IStore;", Stays)]
    [InlineData("public abstract class Store { public abstract void Of(); } public abstract class Mid : Store, IStore; public class Plain : Store { public override void Of() { } }", Stays)]
    [InlineData("public abstract class Store { public abstract void Of(); } public abstract class Mid : Store, IStore; public class Kept : Mid { public override void Of() => _ = \"kept\"; }", "EQ2010")]
    public void ACallOfAnAbstractMethod_IsToldWhereAContractKeepsIt(string store, string answer)
    {
        using var solution = App($"public interface IStore {{ [ServerOnly] void Of(); }} {store}", "public void Go(Store s) => s.Of();");

        AnswerOf(solution).Should().Be(answer);
    }

    /// <summary>A mark in code no module holds is what the code is already, so nothing is told: what an interface writes for a type
    /// that writes its own, or that no type takes, and what no twin has.</summary>
    [Theory]
    [InlineData("public interface IStore { string N() { @ } } public class Store : IStore { public string N() => \"crosses\"; }")]
    [InlineData("public interface IStore { string N() { @ } } public interface ITwo : IStore { string IStore.N() => \"crosses\"; } public class Store : ITwo;")]
    [InlineData("public interface IStore { static virtual string N() { @ } } public class Store : IStore { public string M() => \"crosses\"; }")]
    [InlineData("public interface IStore { string N() => \"crosses\"; private string Help() { @ } } public class Store : IStore;")]
    [InlineData("[ServerOnly] public class Vault { public interface IStore { string N() { @ } } } public class Store : Vault.IStore { public string M() => \"crosses\"; }")]
    [InlineData("public class Store { public string N() => \"crosses\"; ~Store() { string N() { @ } _ = N(); } }")]
    [InlineData("public class Store : StatelessComponent { public override VisualNode Build(ComponentContext c) => Text(\"crosses\", TypeRole.BodyM); ~Store() { string N() { @ } _ = N(); } }")]
    public void AMarkInCodeNoModuleHolds_IsNotRead(string source)
    {
        source = source.Replace("@", "[ServerOnly] static string Of() => \"kept\"; return Of();");
        var split = source.IndexOf("public class Store", StringComparison.Ordinal);
        foreach (var inAProject in split > 0 ? new[] { false, true } : [false])
        {
            using var solution = inAProject
                ? new Solution().Library("Pack", files: ("Model/Contract.cs", $"{Head}\n{source[..split]}")).App("App", references: ["Pack"], files: Files(source[split..]))
                : new Solution().App("App", files: Files(source));

            var built = solution.Build();

            built.Failed.Should().BeFalse(built.Errors);
            string.Join("\n", built.Modules.Select(module => built.Module(module))).Should().Contain("crosses").And.NotContain("kept");
        }

        (string, string)[] Files(string store) => [("Model/Store.cs", $"{Head}\n{store}"),
            ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent {{ public object Go() => new Store(); {Build} }}")];
    }

    /// <summary>A refusal says where the mark to take off is, which for what is handed one is not where the code is.</summary>
    [Theory]
    [InlineData("public class Store : IStore { @ }", "s.On += null", "take the mark off 'IStore.On', which it answers, so it crosses")]
    [InlineData("public class Store : IStore, IOther { @ }", "((IOther)s).On += null", "take [ServerOnly] off 'IStore.On' so it crosses")]
    [InlineData("public class Store : IStore, IAgain { @ }", "s.On += null", "take the mark off 'IStore.On' and 'IAgain.On', which it answers, so it crosses")]
    [InlineData("public class Store : IStore { public void Of() { } @ }", "s.Of()", "'Store.Of' is HOST ONLY ([ServerOnly] on 'IStore.Of')")]
    [InlineData("public class Store { [ServerOnly] public void Of() { } @ }", "s.Of()", "'Store.Of' is HOST ONLY ([ServerOnly])")]
    [InlineData("public class Shelf { [ServerOnly] public virtual void Of() { } } public class Store : Shelf, IStore { public override void Of() { } @ }", "s.Of()", "'Store.Of' is HOST ONLY ([ServerOnly] on 'Shelf.Of' and 'IStore.Of')")]
    [InlineData("public class Shelf { [ServerOnly] public virtual void Of() { } } public class Mid : Shelf { [ServerOnly] public override void Of() { } } public class Store : Mid { public override void Of() { } @ }", "s.Of()", "'Store.Of' is HOST ONLY ([ServerOnly] on 'Mid.Of' and 'Shelf.Of')")]
    [InlineData("public class Store : IStore { [ServerOnly] public void Of() { } @ }", "s.Of()", "'Store.Of' is HOST ONLY ([ServerOnly] on 'Store.Of' and 'IStore.Of')")]
    [InlineData("public class Store : IStore { [method: ServerOnly] @ }", "s.On += null", "take the mark off the accessor and 'IStore.On', which it answers, so it crosses")]
    [InlineData("public class Store { [method: ServerOnly] @ }", "s.On += null", "take the mark off the accessor so it crosses")]
    [InlineData("public class Store : IOther { [method: ServerOnly] @ }", "((IOther)s).On += null", "take [ServerOnly] off 'Store.On' so it crosses")]
    [InlineData("public class Store : IStore, IOther { public void Of() { } @ }", "((IOther)s).Of()", "take [ServerOnly] off 'IStore.Of' so it crosses")]
    [InlineData("public class Store : IOther { [ServerOnly] public void Of() { } @ }", "((IOther)s).Of()", "take [ServerOnly] off 'Store.Of' so it crosses")]
    public void ARefusal_SaysWhereTheMarkIs(string store, string use, string says)
    {
        using var solution = App("public interface IStore { [method: ServerOnly] event Action? On; [ServerOnly] void Of() { } } public interface IAgain { [method: ServerOnly] event Action? On; } public interface IOther { event Action? On; void Of() { } } "
            + store.Replace("@", "public event Action? On; public void Go() => On?.Invoke();"), $"public void Go(Store s) => {use};");

        Told(solution.Build()).Should().ContainSingle().Which.Should().Contain("EQ2010").And.Contain(says);
    }

    /// <summary>The mark is any attribute of that name, so a project that references nothing of the framework marks with one of its
    /// own, on a part of a method as on a type and a method.</summary>
    [Theory]
    [InlineData("[ServerOnly] public string Of() => \"kept\";", Stays)]
    [InlineData("public string Of() { [ServerOnly] static string In() => \"kept\"; return In(); }", Refused)]
    public void AnAttributeOfItsNameThatAProjectDeclares_IsTheMark(string method, string answer)
    {
        using var solution = new Solution()
            .Library("Pack", files: ("Model/Store.cs", $"namespace Pack; public sealed class ServerOnlyAttribute : System.Attribute; public class Store {{ public int N => 1; {method} }}"))
            .App("App", references: ["Pack"], files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent {{ public object Go() => new Pack.Store().N; {Build} }}"));

        AnswerOf(solution).Should().Be(answer);
    }

    /// <summary>The two halves of a partial method are one, so the half that has the body is kept by the mark on the other, whatever
    /// the method's access. A partial event's half with no accessors takes no mark: C# ignores <c>[method: ServerOnly]</c> there
    /// (CS0657).</summary>
    [Theory]
    [InlineData("[ServerOnly] private partial string Of();", "private partial string Of() => \"kept\";")]
    [InlineData("[ServerOnly] partial void Of();", "partial void Of() => _ = \"kept\";")]
    public void AMarkOnOneHalfOfAPartialMethod_KeepsTheOther(string marked, string written)
    {
        using var solution = App($"public partial class Store {{ {marked} public int N => 1; {written} }}", "public object Go() => new Store().N;");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        string.Join("\n", built.Modules.Select(module => built.Module(module))).Should().Contain("class Store").And.NotContain("kept");
    }

    /// <summary>What says itself what it is keeps saying it: an action that answers a marked method is an action, and a method
    /// that only shares the name of one, or hides it, is handed nothing. A <c>Build</c> of what is no component is a method like the
    /// rest, and the half of a default event that crosses takes what it calls with it.</summary>
    [Theory]
    [InlineData("public class Store : IStore { public string Of() => \"kept\"; public string Of(int n) => \"crosses\"; }")]
    [InlineData("public class Shelf : IStore { public string Of() => \"kept\"; } public class Store : Shelf { public new string Of() => \"crosses\"; }")]
    [InlineData("public class Shelf { public virtual string Of() => \"crosses\"; } public class Store : Shelf { [ServerOnly] public override string Of() => \"kept\"; }")]
    [InlineData("public abstract class Plan { public abstract string Build(); public abstract string Render(); } public class Store : Plan { [ServerOnly] public override string Build() => \"kept\"; [ServerOnly] public override string Render() => \"kept\"; public string N() => \"crosses\"; }")]
    [InlineData("public interface IOther { event Action On { [ServerOnly] add => Add(); remove => Drop(); } private void Add() => _ = \"kept\"; private void Drop() => _ = \"crosses\"; } public class Store : IOther;")]
    [InlineData("public abstract class Shelf { public abstract string Of(); } public abstract class Mid : Shelf, IStore; public class Store : Shelf { public override string Of() => \"crosses\"; }")]
    [InlineData("public abstract class Shelf { public abstract string Of(); } public class Mid : Shelf, IStore { public override string Of() => \"kept\"; } public class Store : Shelf { public override string Of() => \"crosses\"; }")]
    [InlineData("public class Shelf { public virtual string Of() => \"kept\"; } public class Mid : Shelf, IStore; public class Store : Shelf { public override string Of() => \"crosses\"; }")]
    [InlineData("public interface IG<T> { [ServerOnly] string Of(T t); } public abstract class Line : IG<int> { public abstract string Of(int n); public abstract string Of(string n); } public abstract class Mid : Line, IG<string>; "
        + "public class Store : Line { public override string Of(int n) => \"kept\"; public override string Of(string n) => \"crosses\"; }")]
    [InlineData("public interface IOn { [method: ServerOnly] event Action On; } public abstract class Shelf { public abstract event Action On; } public abstract class Mid : Shelf, IOn; public class Store : Shelf { public override event Action On { add => _ = \"crosses\"; remove { } } }")]
    [InlineData("public interface IOn { [method: ServerOnly] event Action On; } public class Shelf { public virtual event Action On { add => _ = \"kept\"; remove { } } } public class Mid : Shelf, IOn; public class Store : Shelf { public override event Action On { add => _ = \"crosses\"; remove { } } }")]
    public void WhatIsHandedNoMark_Crosses(string store)
    {
        // What the store is asked by name is its own, whatever a sibling of it answers.
        var use = store.Contains("override string Of() => \"crosses\"") ? "new Store().Of()" : store.Contains("class Line") ? "((Line)new Store()).Of(\"a\")" : "new Store()";
        using var solution = App($"public interface IStore {{ [ServerOnly] string Of(); }} {store}",
            $"public object Go() => {use}; {(store.Contains("override event") ? "public void On(Store s) => s.On += () => { };" : "")}");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        string.Join("\n", built.Modules.Select(module => built.Module(module))).Should().Contain("crosses").And.NotContain("kept");
    }

    /// <summary>A local function and a lambda are refused in every body a module is written from, once each, at the mark, and a page
    /// reads the message to know where the code goes.</summary>
    [Theory]
    [InlineData("public class Store { public string N { get { [ServerOnly] static string Of() => \"kept\"; return Of(); } } }", "new Store().N")]
    [InlineData("public class Store { private readonly Func<string> _of = [ServerOnly] () => \"kept\"; public string N() => _of(); }", "new Store().N()")]
    [InlineData("public class Store { public Store() { [ServerOnly] static string Of() => \"kept\"; _ = Of(); } }", "new Store()")]
    [InlineData("public class Store { public string N() { string At() { [ServerOnly] static string Of() => \"kept\"; return Of(); } return At(); } }", "new Store().N()")]
    [InlineData("public static class Store { public static string N() { [ServerOnly] static string Of() => \"kept\"; return Of(); } }", "Store.N()")]
    [InlineData("public interface IStore { string N() { [ServerOnly] static string Of() => \"kept\"; return Of(); } } public class Store : IStore; public class Shelf : IStore;", "(IStore)(1 > 0 ? new Store() : new Shelf())")]
    [InlineData("public interface IStore { string N() => Help(); private string Help() { [ServerOnly] static string Of() => \"kept\"; return Of(); } } public class Store : IStore;", "((IStore)new Store()).N()")]
    [InlineData("", "((Func<string>)([ServerOnly] () => \"kept\"))()")]
    public void AMarkOnAPartOfAMethod_IsRefusedOnce(string source, string use)
    {
        using var solution = App(source, $"public object Go() => {use};");

        var told = Told(solution.Build()).Should().ContainSingle().Subject;

        told.Should().Contain("error EQ2019").And.Contain("Move the code into a [ServerOnly] method");
        told.Should().Contain(source.Length == 0 ? "Home.cs(3," : "Store.cs(2,");
    }

    /// <summary>In code that stays on the server the mark says what is so already.</summary>
    [Fact]
    public void AMarkInsideServerCode_IsNotRead()
    {
        const string Of = "[ServerOnly] static string Of() => \"kept\";";
        using var solution = App($"public class Store {{ [ServerOnly] public string N() {{ {Of} return Of(); }} }}",
            $"[ServerAction] public async System.Threading.Tasks.Task<string> Load() {{ {Of} await System.Threading.Tasks.Task.Yield(); return Of(); }} public object Go() => new Store();");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        string.Join("\n", built.Modules.Select(module => built.Module(module))).Should().NotContain("kept");
    }

    private static string AnswerOf(string source, string use)
    {
        using var solution = App(source, $"public object Go() => {use};");
        return AnswerOf(solution);
    }

    private static string AnswerOf(Solution solution)
    {
        var built = solution.Build();
        return built.Failed ? string.Join(" ", Told(built).Select(line => line.Split("error ")[1][..6]).Distinct())
            : built.Modules.Any(module => built.Module(module)!.Contains("kept")) ? Ships : Stays;
    }

    /// <summary>Whether C# compiles <paramref name="source"/>, and reads every mark in it: one on a target the place does not have
    /// is a warning there, and marks nothing.</summary>
    private static bool IsTakenByCSharp(string source) => CSharpCompilation.Create("Places",
            new[] { $"{Head}\n{source}", Unions }.Select(text => CSharpSyntaxTree.ParseText(text, ParseDefaults.Options)),
            ReferencesOfAnApp(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable))
        .GetDiagnostics().All(told => told.Severity != DiagnosticSeverity.Error && told.Id is not ("CS0657" or "CS0658"));

    private static IEnumerable<MetadataReference> ReferencesOfAnApp() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Where(path => Path.GetFileName(path).StartsWith("System."))
            .Append(typeof(ServerOnlyAttribute).Assembly.Location).Append(typeof(eQuantic.UI.Components.UI).Assembly.Location)
            .Append(typeof(eQuantic.UI.Web.HtmlElement).Assembly.Location).Distinct().Select(TestReferences.Of);

    /// <summary>The nodes of C#'s syntax an attribute list is written on, but the statements, on which C# takes none but a local
    /// function's, a parameter of a function pointer's type, whose list the parser never fills, and what did not parse.</summary>
    private static IEnumerable<Type> NodesThatHoldAttributes() => typeof(ClassDeclarationSyntax).Assembly.GetExportedTypes()
        .Where(type => !type.IsAbstract && typeof(SyntaxNode).IsAssignableFrom(type) && type.GetProperty("AttributeLists") is not null
            && (!typeof(StatementSyntax).IsAssignableFrom(type) || type == typeof(LocalFunctionStatementSyntax))
            && type != typeof(GlobalStatementSyntax) && type != typeof(FunctionPointerParameterSyntax) && type != typeof(IncompleteMemberSyntax));

    private static Solution App(string source, string members) => new Solution().App("App", files: [
        ("Model/Store.cs", $"{Head}\n{source}"),
        ("Model/Unions.cs", Unions),
        ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent {{ {members} {Build} }}")]);

    private static List<string> Told(Built built) => built.Errors.Split('\n').Where(line => line.Contains("error EQ")).ToList();
}
