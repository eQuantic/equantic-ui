using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The code of a type that stays on the server is in no module, its own or another type's (#3190).
/// <para>
/// The build asks a member's MARK in many places, and one place that copies a body asked nothing of the type around it: a
/// default of an interface declared inside a <c>[ServerOnly]</c> class was written into the twin of every type that took
/// it. So the question is walked here as a table and not as that case: each way a body reaches a module
/// (<see cref="Ways"/>), against each way a type is kept (<see cref="Kept"/>), in the app and in a project it references.
/// Each way holds a text of its own, and the same types built with nothing marked hold every one of them in a module, so a
/// way that travels nowhere cannot pass for one that is kept.
/// </para>
/// <para>
/// A type that crosses goes on without what it took, as it does without a method marked <c>[ServerOnly]</c>, and client code
/// that uses the member is refused where it is written, whichever type it names.
/// </para>
/// </summary>
public sealed class WhatStaysOnTheServerWithItsTypeTests
{
    private const string Head = "using eQuantic.UI.Primitives;\nusing Keep = eQuantic.UI.Primitives.ServerOnlyAttribute;\n\nnamespace Shared.Model;\n\n";

    /// <summary>What stands before the members a kept type declares and after them, and how code outside names it.</summary>
    private static readonly Dictionary<string, (string Open, string Close, string Named)> Kept = new()
    {
        ["the mark on a class"] = ("[ServerOnly] public class Vault {", "}", "Vault"),
        ["on a static class"] = ("[ServerOnly] public static class Vault {", "}", "Vault"),
        ["on a struct"] = ("[ServerOnly] public struct Vault {", "}", "Vault"),
        ["on a record"] = ("[ServerOnly] public record Vault {", "}", "Vault"),
        ["on a generic class"] = ("[ServerOnly] public class Vault<T> {", "}", "Vault<int>"),
        ["on a component"] = ("[ServerOnly] public class Vault : StatelessComponent { public override VisualNode Build(ComponentContext context) => Text(\"x\");", "}", "Vault"),
        ["through an alias"] = ("[Keep] public class Vault {", "}", "Vault"),
        ["on another declaration"] = ("[ServerOnly] public partial class Vault { } public partial class Vault {", "}", "Vault"),
        ["on a class it derives from"] = ("[ServerOnly] public class Root { } public class Vault : Root {", "}", "Vault"),
        ["on a type around it"] = ("[ServerOnly] public class Vault { public class In {", "} }", "Vault.In"),
        ["on a type around a struct"] = ("[ServerOnly] public static class Vault { public struct In {", "} }", "Vault.In"),
        ["on a type around an interface"] = ("[ServerOnly] public class Vault { public interface In {", "} }", "Vault.In"),
        ["on a class the type around it derives from"] = ("[ServerOnly] public class Root { } public class Vault : Root { public class In {", "} }", "Vault.In"),
        ["an attribute class"] = ("public class VaultAttribute : Attribute {", "}", "VaultAttribute"),
        ["a class over an attribute class"] = ("public class RootAttribute : Attribute { } public class Vault : RootAttribute {", "}", "Vault"),
    };

    /// <summary>What the type declares, and what a type outside takes of it. <c>@</c> is the type's name and <c>#</c> the
    /// text of the way.</summary>
    private static readonly (string Way, string Declared, string Outside)[] Ways =
    [
        ("a default method", "public interface IA { string Go() => \"#\"; }", "public class A : @.IA { }"),
        ("one with a block", "public interface IB { string Go() { var s = \"#\"; return s; } }", "public class B : @.IB { }"),
        ("a default property", "public interface IC { string Go => \"#\"; }", "public class C : @.IC { }"),
        ("one with accessors", "public interface ID { string Go { get => \"#\"; set { } } }", "public class D : @.ID { }"),
        ("a default indexer", "public interface IE { string this[int i] => \"#\"; }", "public class E : @.IE { }"),
        ("a default event", "public interface IF { event Action Go { add { Console.WriteLine(\"#\"); } remove { } } }", "public class F : @.IF { }"),
        ("a helper of a default", "public interface IG { string Go() => Help(); private string Help() => \"#\"; }", "public class G : @.IG { }"),
        ("a default of a generic interface", "public interface IH<U> { string Go(U u) => \"#\"; }", "public class H : @.IH<int> { }"),
        ("the default of another kept interface", "public interface II0 { string Go(); } public interface II : II0 { string II0.Go() => \"#\"; }", "public class I : @.II { }"),
        ("the default of an interface that crosses", "public interface IJ : IJ0 { string IJ0.Go() => \"#\"; }", "public interface IJ0 { string Go(); } public class J : @.IJ { }"),
        ("a default through an interface that crosses", "public interface IK { string Go() => \"#\"; }", "public interface IK1 : @.IK { } public class K : IK1 { }"),
        ("a default a record takes", "public interface IL { string Go() => \"#\"; }", "public record L(int N) : @.IL;"),
        ("a default a struct takes", "public interface IM { string Go() => \"#\"; }", "public struct M : @.IM { public int N; }"),
        ("a default a component takes", "public interface IN { string Go() => \"#\"; }", "public class N : StatelessComponent, @.IN { public override VisualNode Build(ComponentContext context) => Text(\"x\"); }"),
        ("a default a stateful component takes", "public interface IO { string Go() => \"#\"; }", "public class O : StatefulComponent, @.IO { public override VisualNode Build(ComponentContext context) => Text(\"x\"); }"),
        ("a default a nested type takes", "public interface IP { string Go() => \"#\"; }", "public class P0 { public class P : @.IP { } }"),
        ("a default beside a base", "public interface IQ { string Go() => \"#\"; }", "public class Q0 { } public class Q : Q0, @.IQ { }"),
        ("an interface's static", "public interface IR { static string Go() => \"#\"; }", ""),
        ("a class's own", "public class S { public string Go() => \"#\"; }", ""),
        ("a field's start", "public class T0 { public string Go = \"#\"; }", ""),
        ("a constructor's", "public class T1 { public string Go; public T1() { Go = \"#\"; } }", ""),
        ("a record's own", "public record T2(int N) { public string Go() => \"#\"; }", ""),
        ("a struct's own", "public struct T3 { public int N; public string Go() => \"#\"; }", ""),
        ("a static class's", "public static class T4 { public static string Go() => \"#\"; }", ""),
        ("a static class's that holds state", "public static class T5 { public static int Seen; public static string Go() => \"#\"; }", ""),
        ("the other half of a partial class", "public partial class T6 { } public partial class T6 { public string Go() => \"#\"; }", ""),
        ("a component's own", "public class T7 : StatelessComponent { public override VisualNode Build(ComponentContext context) => Text(\"#\"); }", ""),
        ("an exception's", "public class T8(int n) : Exception(\"#\") { public int Count => n; }", ""),
        ("a derived class's", "public class T9 { public virtual string Go() => \"x\"; } public class T10 : T9 { public override string Go() => \"#\"; }", ""),
        ("a class's operator", "public class T11 { public static string operator +(T11 a, int b) => \"#\"; }", ""),
        ("a class's conversion", "public class T12 { public static implicit operator string(T12 a) => \"#\"; }", ""),
        ("a record that takes a kept default", "public interface IS { string Go() => \"#\"; } public record T13(int N) : IS;", ""),
    ];

    /// <summary>Every type outside that takes something, so a referenced project's reach the build: it writes the ones a
    /// module names.</summary>
    private const string Takers =
        "new A(), new B(), new C(), new D(), new E(), new F(), new G(), new H(), new I(), new J(), new K(), new L(1), new M(), new O(), new P0.P(), new Q()";

    /// <summary>What names the types a kept one declares, from client code: a nested type reaches a module when one names it.
    /// An exception is named apart, by the control alone: how one that stays is refused is its own rule (#3028).</summary>
    private const string Owners =
        "@.IR.Go(), new @.S(), new @.T0(), new @.T1(), new @.T2(1), new @.T3(), @.T4.Go(), @.T5.Go(), new @.T6(), new @.T10(), new @.T11(), new @.T12(), new @.T13(1)";

    private static string TextOf(int way) => $"way-{way}-stays";

    private static Built Build(Solution solution, string open, string close, string named, bool inAProject, string home = Takers)
    {
        string Filled(Func<(string Way, string Declared, string Outside), string> part) =>
            string.Join("\n", Ways.Select((way, i) => part(way).Replace("@", named).Replace("#", TextOf(i))));
        (string, string)[] types =
        [
            ("Model/Kept.cs", $"{Head}{open}\n{Filled(way => way.Declared)}\n{close}\n"),
            ("Model/Takers.cs", $"{Head}{Filled(way => way.Outside)}\n"),
        ];
        var page = ("Screens/Home.cs",
            $$"""
            using Shared.Model;
            using eQuantic.UI.Primitives;

            namespace App.Screens;

            public sealed class Home : StatelessComponent
            {
                private object[] All() => [{{home.Replace("@", named)}}];
                public override VisualNode Build(ComponentContext context) => Text(All().Length.ToString());
            }

            """);
        return (inAProject
            ? solution.Library("Shared", globalUsings: SharedLibrary.Factories, files: types)
                .App("App", references: ["Shared"], globalUsings: SharedLibrary.Factories, files: [page])
            : solution.App("App", globalUsings: SharedLibrary.Factories, files: [.. types, page])).Build();
    }

    private static List<string> WaysHeld(Built built) =>
        Ways.Where((_, i) => built.Modules.Any(module => built.Module(module)!.Contains(TextOf(i), StringComparison.Ordinal)))
            .Select(way => way.Way).ToList();

    public static TheoryData<string, bool> EachKeptType()
    {
        var data = new TheoryData<string, bool>();
        foreach (var kept in Kept.Keys)
        {
            data.Add(kept, false);
            data.Add(kept, true);
        }
        return data;
    }

    /// <summary>The control: with nothing marked, each way's text is in a module, so the walk below asks something.</summary>
    [Fact]
    public void WithNothingMarked_EachWaysCodeIsInAModule()
    {
        using var solution = new Solution();

        var built = Build(solution, "public class Vault {", "}", "Vault", inAProject: false, $"{Takers}, {Owners}, new @.T8(1)");

        WaysHeld(built).Should().Equal(Ways.Select(way => way.Way));
        built.Failed.Should().BeFalse(built.Errors);
    }

    [Theory]
    [MemberData(nameof(EachKeptType))]
    public void ATypeThatStays_KeepsWhatItDeclares_WhateverTakesIt(string kept, bool inAProject)
    {
        using var solution = new Solution();
        var (open, close, named) = Kept[kept];

        var built = Build(solution, open, close, named, inAProject);

        WaysHeld(built).Should().BeEmpty();
        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().Contain(["Home", "A", "K", "L", "M", "O", "P0$P"], "what takes the member crosses without it");
    }

    /// <summary>And what it declares is refused where client code names it, with nothing of it in a module all the same.</summary>
    [Theory]
    [MemberData(nameof(EachKeptType))]
    public void ATypeThatStays_KeepsWhatItDeclares_WhereClientCodeNamesIt(string kept, bool inAProject)
    {
        using var solution = new Solution();
        var (open, close, named) = Kept[kept];

        var built = Build(solution, open, close, named, inAProject, Owners);

        built.Errors.Split('\n').Count(line => line.Contains("Home.cs(8,") && line.Contains("error EQ2010"))
            .Should().Be(Owners.Split(", ").Length, built.Errors);
        WaysHeld(built).Should().BeEmpty();
    }

    /// <summary>A static class's extensions, which C# takes at the top of a file alone.</summary>
    [Theory]
    [InlineData("public", true)]
    [InlineData("[ServerOnly] public", false)]
    [InlineData("[Keep] public", false)]
    [InlineData("[ServerOnly] public static partial class Exts { } public", false)]
    public void AStaticClasssExtensions_StayWithIt(string before, bool crosses)
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Exts.cs", $$"""{{Head}}{{before}} static partial class Exts { public static string Of(this int n) => "way-a-stays"; extension(string s) { public string At => "way-b-stays"; public string Go() => "way-c-stays"; } }"""),
            ("Screens/Home.cs", Page("Text(3.Of() + \"a\".At + \"a\".Go())", "")),
        ]);

        var built = solution.Build();

        built.Failed.Should().Be(!crosses, built.Errors);
        built.Modules.SelectMany(module => new[] { "a", "b", "c" }.Where(way => built.Module(module)!.Contains($"way-{way}-stays")))
            .Should().BeEquivalentTo(crosses ? ["a", "b", "c"] : Array.Empty<string>());
    }

    private static string Page(string drawn, string members) =>
        $$"""
        using Shared.Model;
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            {{members}}
            public override VisualNode Build(ComponentContext context) => {{drawn}};
        }

        """;

    private static Built BuildUse(Solution solution, string kept, string outside, string use, bool inAProject, string drawn = "Text(\"x\")")
    {
        (string, string)[] types = [("Model/Kept.cs", $"{Head}[ServerOnly] public class Vault {{ {kept} }}\n"), ("Model/Takers.cs", $"{Head}{outside}\n")];
        var page = ("Screens/Home.cs", Page(drawn, use));
        return (inAProject
            ? solution.Library("Shared", globalUsings: SharedLibrary.Factories, files: types)
                .App("App", references: ["Shared"], globalUsings: SharedLibrary.Factories, files: [page])
            : solution.App("App", globalUsings: SharedLibrary.Factories, files: [.. types, page])).Build();
    }

    private const string Crossing = "public interface IB : Vault.IA { } public class T : IB { }";
    private const string Implementing = "public class T : Vault.IA { }";
    private const string Counted = "public interface IB : Vault.IA { int Count => 1; } public class T : IB { }";
    private const string Sliced = "public interface IB : Vault.IA { string Slice(int a, int b) => \"x\"; } public class T : IB { }";
    private const string Holding = Crossing + " public class Holder { public int N { get; set; } public IB B { get; } = new T(); }";
    private const string HoldingASequence = "public interface IB : Vault.IA, IEnumerable<int> { } public class T : IB { public IEnumerator<int> GetEnumerator() { yield return 1; } "
        + "System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); } public class Holder { public IB B { get; } = new T(); }";
    private const string Sequence = "IEnumerator<int> IEnumerable<int>.GetEnumerator() { yield return 1; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => null!;";
    private const string Text = "string IFormattable.ToString(string? f, IFormatProvider? p) => \"s\";";

    /// <summary>What the kept interface declares, what takes it, the client code that uses it, and the member the refusal names.</summary>
    public static TheoryData<string, string, string, string> EachUse() => new()
    {
        { "string Go() => \"s\";", Crossing, "string U(T t) => ((IB)t).Go();", "Shared.Model.Vault.IA.Go" },
        { "string Go() => \"s\";", Crossing, "string U(IB t) => t.Go();", "Shared.Model.Vault.IA.Go" },
        { "string Go() => \"s\";", Crossing, "string? U(IB? t) => t?.Go();", "Shared.Model.Vault.IA.Go" },
        { "string Go() => \"s\";", Crossing, "Func<string> U(IB t) => t.Go;", "Shared.Model.Vault.IA.Go" },
        { "string Go() => \"s\";", Crossing, "string U<X>(X t) where X : IB => t.Go();", "Shared.Model.Vault.IA.Go" },
        { "string Go() => \"s\";", Implementing, "string U(T t) => ((Vault.IA)t).Go();", "Shared.Model.Vault.IA.Go" },
        { "string Go => \"s\";", Crossing, "string U(IB t) => t.Go;", "Shared.Model.Vault.IA.Go" },
        { "string Go => \"s\";", Crossing, "string? U(IB? t) => t?.Go;", "Shared.Model.Vault.IA.Go" },
        { "string Go => \"s\";", Crossing, "bool U(object t) => t is IB { Go: \"s\" };", "Shared.Model.Vault.IA.Go" },
        { "string Go { get => \"s\"; set { } }", Crossing, "void U(IB t) => t.Go = \"x\";", "Shared.Model.Vault.IA.Go" },
        { "string Go { get => \"s\"; set { } }", Crossing, "void U(IB t) => t.Go += \"x\";", "Shared.Model.Vault.IA.Go" },
        { "string this[int i] => \"s\";", Crossing, "string U(IB t) => t[1];", "Shared.Model.Vault.IA.this[]" },
        { "string this[int i] => \"s\";", Crossing, "string? U(IB? t) => t?[1];", "Shared.Model.Vault.IA.this[]" },
        { "string this[int i] { get => \"s\"; set { } }", Crossing, "void U(IB t) => t[1] = \"x\";", "Shared.Model.Vault.IA.this[]" },
        { "event Action Go { add { } remove { } }", Crossing, "void U(IB t) => t.Go += () => { };", "Shared.Model.Vault.IA.add_Go" },
        // A sealed one is the interface's own whatever takes it, and no type that crosses can hold it.
        { "sealed string Go() => \"s\";", Crossing, "string U(IB t) => t.Go();", "Shared.Model.Vault.IA.Go" },
        { "sealed string Go => \"s\";", Crossing, "string U(IB t) => t.Go;", "Shared.Model.Vault.IA.Go" },
        { "sealed string this[int i] => \"s\";", Crossing, "string U(IB t) => t[1];", "Shared.Model.Vault.IA.this[]" },
        { "sealed event Action Go { add { } remove { } }", Crossing, "void U(IB t) => t.Go += () => { };", "Shared.Model.Vault.IA.add_Go" },
        { "void Deconstruct(out int a, out int b) { a = 1; b = 2; }", Crossing, "int U(IB t) { var (a, b) = t; return a + b; }", "Shared.Model.Vault.IA.Deconstruct" },
        // What C# calls for the code where nothing names it: the count and the indexer of `^`, the slice of a range.
        { "int Count => 1; string this[int i] => \"s\";", Crossing, "string U(IB t) => t[^1];", "Shared.Model.Vault.IA.Count" },
        { "int Count => 1; string this[int i] { get => \"s\"; set { } }", Crossing, "void U(IB t) => t[^1] = \"x\";", "Shared.Model.Vault.IA.Count" },
        { "string this[int i] => \"s\";", Counted, "string U(IB t) => t[^1];", "Shared.Model.Vault.IA.this[]" },
        { "string Slice(int a, int b) => \"s\";", Counted, "string U(IB t) => t[0..1];", "Shared.Model.Vault.IA.Slice" },
        { "int Count => 1;", Sliced, "string U(IB t) => t[1..];", "Shared.Model.Vault.IA.Count" },
        { "int Count => 1;", Sliced, "string U(IB t) => t[0..^1];", "Shared.Model.Vault.IA.Count" },
        { "int Count => 1;", Sliced, "string U(IB t) => t[^1..1];", "Shared.Model.Vault.IA.Count" },
        // An initializer over what a member holds.
        { "string Go { get => \"s\"; set { } }", Holding, "object U() => new Holder { B = { Go = \"x\" } };", "Shared.Model.Vault.IA.Go" },
        { "Holder Go => new();", Holding, "object U() => new Holder { B = { Go = { N = 1 } } };", "Shared.Model.Vault.IA.Go" },
        { "string this[int i] { get => \"s\"; set { } }", Holding, "object U() => new Holder { B = { [1] = \"x\" } };", "Shared.Model.Vault.IA.this[]" },
        { "void Add(int n) { }", HoldingASequence, "object U() => new Holder { B = { 1 } };", "Shared.Model.Vault.IA.Add" },
    };

    [Theory]
    [MemberData(nameof(EachUse))]
    public void ClientCodeThatUsesWhatATypeTookOfOneThatStays_IsRefusedWhereItIsWritten(string member, string takers, string use, string named)
    {
        foreach (var inAProject in new[] { false, true })
        {
            using var solution = new Solution();

            var built = BuildUse(solution, $"public interface IA {{ {member} }}", takers, use, inAProject);

            OneRefusal(built, "Home.cs(8,").Should().Contain($"'{named}' is declared in a type that stays on the server");
        }
    }

    /// <summary>The same through a contract of the app's that crosses, where the kept interface is what implements it.</summary>
    [Theory]
    [InlineData("IRoot", "string IRoot.Go() => \"s\";", "string U(IRoot t) => t.Go();", "IRoot.Go", "Go")]
    [InlineData("IRoot", "string IRoot.Go() => \"s\";", "string U() => ((IRoot)new T()).Twice();", "IRoot.Go", "Go", "Takers.cs(6,")]
    [InlineData("IRead", "string IRead.Go => \"s\";", "string U(IRead t) => t.Go;", "IRead.Go", "Go")]
    [InlineData("IRead", "string IRead.this[int i] => \"s\";", "string U(IRead t) => t[1];", "IRead.this[]", "this[]")]
    public void AContractThatCrosses_IsRefusedWhereAKeptInterfaceImplementsIt(string contract, string member, string use, string asked,
        string answered, string at = "Home.cs(8,")
    {
        using var solution = new Solution();

        var built = BuildUse(solution, $"public interface IA : {contract} {{ {member} }}",
            contract switch
            {
                "IRoot" => "public interface IRoot { string Go(); string Twice() => Go(); }\npublic class T : Vault.IA { }".ReplaceLineEndings("\n"),
                "IRead" => member.Contains("this") ? "public interface IRead { string this[int i] { get; } } " + Implementing : "public interface IRead { string Go { get; } } " + Implementing,
                _ => Implementing,
            }, use, inAProject: false);

        // A default that crosses calls the member for itself, so it is refused where it stands too, whoever calls it.
        var refused = built.Errors.Split('\n').Where(line => line.Contains("error ") && line.Contains(at)).ToList();
        refused.Should().ContainSingle(built.Errors).Which.Should().Contain("error EQ2010")
            .And.Contain($"'{(asked.StartsWith("IRe", StringComparison.Ordinal) || asked.StartsWith("IRo", StringComparison.Ordinal) ? "Shared.Model." : "")}{asked}' may reach 'Shared.Model.Vault.IA.{answered}'");
    }

    /// <summary>What .NET is answered by a kept interface alone, in each of the ways the browser asks for it with no name in the code.</summary>
    public static TheoryData<string, string, string, string> EachContractTheBrowserCalls() => new()
    {
        { "IDisposable", "void IDisposable.Dispose() { }", "IDisposable.Dispose", "void U() { using var t = new T(); }" },
        { "IDisposable", "void IDisposable.Dispose() { }", "IDisposable.Dispose", "void U() => V(new T()); void V(IDisposable t) => t.Dispose();" },
        { "IAsyncDisposable", "ValueTask IAsyncDisposable.DisposeAsync() => default;", "IAsyncDisposable.DisposeAsync", "async Task U() { await using var t = new T(); }" },
        { "IComparable", "int IComparable.CompareTo(object? o) => 1;", "IComparable.CompareTo", "object U() => new T();" },
        { "IEnumerable<int>", Sequence, "Collections.Generic.IEnumerable<int>.GetEnumerator", "int U() { foreach (var n in new T()) return n; return 0; }" },
        { "IEnumerable<int>", Sequence, "Collections.Generic.IEnumerable<int>.GetEnumerator", "string U(bool b, int[] a) => string.Join(\",\", b ? new T() : a);" },
        { "IEnumerable<int>", Sequence, "Collections.Generic.IEnumerable<int>.GetEnumerator", "int U() => new[] { new T() }.SelectMany(x => x).Sum();" },
        { "IEnumerable<int>", Sequence, "Collections.Generic.IEnumerable<int>.GetEnumerator", "string U() => V(new T()); string V<X>(X t) where X : T => string.Join(\",\", t);" },
        { "IComparable<T>", "int IComparable<T>.CompareTo(T? o) => 1;", "IComparable<Shared.Model.T>.CompareTo", "object U() => new[] { new T() }.OrderBy(t => t).ToList();" },
        { "IComparer<int>", "int IComparer<int>.Compare(int a, int b) => 1;", "Collections.Generic.IComparer<int>.Compare", "void U(List<int> l) => l.Sort(new T());" },
        { "IEquatable<T>", "bool IEquatable<T>.Equals(T? o) => true;", "IEquatable<Shared.Model.T>.Equals", "bool U(T t) => new T().Equals(t);" },
        { "IFormattable", Text, "IFormattable.ToString", "string U() => $\"{new T()}\";" },
        { "IFormattable", Text, "IFormattable.ToString", "string U() { object t = new T(); return $\"{t}\"; }" },
    };

    /// <summary>
    /// A contract the browser calls for itself, which a type has only from an interface that stays: the type is refused, where
    /// client code names it, and once however it is used. Asked at each call, the ones a strategy lowers by itself said nothing,
    /// <c>t.Dispose()</c> over an <c>IDisposable</c> among them, and the ones that did ask refused every array of the app's.
    /// </summary>
    [Theory]
    [MemberData(nameof(EachContractTheBrowserCalls))]
    public void ATypeThatLeavesOnTheServerWhatTheBrowserCalls_IsRefusedWhereItIsNamed(string contract, string member, string asked, string use)
    {
        foreach (var inAProject in new[] { false, true })
        {
            using var solution = new Solution();

            var built = BuildUse(solution, $"public interface IA : {contract} {{ {member} }}", "public interface IB : Vault.IA { } public class T : IB { }", use, inAProject);

            OneRefusal(built, "Home.cs(8,").Should().Contain($"'Shared.Model.T' has 'System.{asked}' only from 'Shared.Model.Vault.IA'");
        }
    }

    /// <summary>One member is enough, a property as a method, and one the generic walk does not answer as well: a type that walks by
    /// itself and counts by the kept interface alone, and a cursor of its own that moves by it.</summary>
    [Theory]
    [InlineData("IReadOnlyCollection<int> { int IReadOnlyCollection<int>.Count => 1; }", "Collections.Generic.IReadOnlyCollection<int>.Count",
        "public IEnumerator<int> GetEnumerator() => new List<int>().GetEnumerator(); System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();")]
    [InlineData("IEnumerator<int> { bool System.Collections.IEnumerator.MoveNext() => false; }", "Collections.IEnumerator.MoveNext",
        "public int Current => 1; object System.Collections.IEnumerator.Current => 1; public void Reset() { } public void Dispose() { }")]
    public void ATypeThatLeavesOneMemberOnTheServer_IsRefusedForIt(string contract, string asked, string own)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, $"public interface IA : {contract}", $"public class T : Vault.IA {{ {own} }}", "object U() => new T();", inAProject: false);

        OneRefusal(built, "Home.cs(8,").Should().Contain($"'Shared.Model.T' has 'System.{asked}' only from 'Shared.Model.Vault.IA'");
    }

    /// <summary>A contract of the SDK's is its runtime's to call.</summary>
    [Fact]
    public void ATypeThatLeavesOnTheServerWhatTheRuntimeCalls_IsRefused()
    {
        using var solution = new Solution();

        var built = BuildUse(solution, "public interface IA : eQuantic.UI.Primitives.IClock { IDisposable eQuantic.UI.Primitives.IClock.Every(TimeSpan every, Action tick) => null!; }",
            Implementing, "object U() => new T();", inAProject: false);

        OneRefusal(built, "Home.cs(8,").Should().Contain("'Shared.Model.T' has 'eQuantic.UI.Primitives.IClock.Every' only from 'Shared.Model.Vault.IA'");
    }

    /// <summary>What the server alone asks a page, its status and its loading, stays with the kept interface that answers it, and
    /// the page crosses.</summary>
    [Theory]
    [InlineData("IHandleStatus", "int eQuantic.UI.Primitives.IHandleStatus.StatusCode => 40404;", "40404")]
    [InlineData("IServerPrefetch", "Task eQuantic.UI.Primitives.IServerPrefetch.PrefetchAsync(IServiceProvider services, System.Threading.CancellationToken cancel) { Console.WriteLine(\"way-loads\"); return Task.CompletedTask; }", "way-loads")]
    public void WhatTheServerAloneAsksAPage_StaysWithTheInterfaceThatAnswersIt(string contract, string member, string code)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, $"public interface IA : eQuantic.UI.Primitives.{contract} {{ {member} }}",
            "public class T : StatelessComponent, Vault.IA { public override VisualNode Build(ComponentContext context) => Text(\"x\"); }", "object U() => new T();", inAProject: false);

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("T").Should().NotBeNull().And.NotContain(code);
    }

    /// <summary>A record, a struct and a component, whose value is rebuilt or drawn by its own class, are refused where the type
    /// is declared, at the interface that brings the contract: a page that only receives one names it nowhere.</summary>
    [Theory]
    [InlineData("public struct T : Vault.IA { }", "object U() => new T();", "Takers.cs(6,19)")]
    [InlineData("public struct T : Vault.IA { }", "object U() => new T[2];", "Takers.cs(6,19)")]
    [InlineData("public struct T : Vault.IA { public int N; }", Received, "Takers.cs(6,19)")]
    [InlineData("public record struct T(int N) : Vault.IA { }", Received, "Takers.cs(6,33)")]
    [InlineData("public record T(int N) : Vault.IA { }", Received, "Takers.cs(6,26)")]
    [InlineData("public class T : Vault.IA { } public class L : T { }", "object U() => new L();", "Home.cs(8,")]
    [InlineData("public record T : Vault.IA { }", "object U() => new T();", "Takers.cs(6,19)")]
    [InlineData("public record T(int N) : Vault.IA { } public record L(int N) : T(N);", "object U() => new L(1);", "Takers.cs(6,26)")]
    [InlineData("public record struct T(int N) : Vault.IA { }", "object U() => new T(1);", "Takers.cs(6,33)")]
    [InlineData("public class T<X> : Vault.IA { }", "object U() => new T<int>();", "Home.cs(8,")]
    [InlineData("public class T : StatelessComponent, Vault.IA { public override VisualNode Build(ComponentContext context) => Text(\"x\"); }", "", "Takers.cs(6,38)")]
    [InlineData("public interface IB : Vault.IA { } public record T(int N) : IB { }", Received, "Takers.cs(6,61)")]
    public void EachKindOfTypeThatLeavesOnTheServerWhatTheBrowserCalls_IsRefusedOnce(string takers, string use, string at)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, "public interface IA : IDisposable { void IDisposable.Dispose() { } }", takers, use, inAProject: false);

        OneRefusal(built, at).Should().Contain("has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'");
    }

    /// <summary>A page that names the type of what a Server Action answers nowhere but in the action.</summary>
    private const string Received =
        "[ServerAction] public Task<T> Load() => Task.FromResult(default(T)!); async Task<int> U() { using var t = await Load(); return 1; }";

    /// <summary>
    /// What a kept interface answers .NET with is no question to the code beside it: a walk of an array, a list or what LINQ
    /// makes, a disposal, an order and a text over the contract itself, whoever takes the interface, where client code names no
    /// type that has the contract from it. And one that declares the contract itself crosses.
    /// </summary>
    [Theory]
    [InlineData("int U(int[] t) { var n = 0; foreach (var x in t) n += x; return n; }")]
    [InlineData("string U(string[] t) { var n = \"\"; foreach (var x in t) n += x; return n; }")]
    [InlineData("int U((int, int)[] t) { var n = 0; foreach (var (a, b) in t) n += a + b; return n; }")]
    [InlineData("int[] U(int[] t) => [.. t, t.Sum()];")]
    [InlineData("string U(List<int> t) { var n = \"\"; foreach (var x in t) n += x; return n + string.Join(\",\", t) + string.Join(\",\", new[] { 1 }); }")]
    [InlineData("int U(int[] t) { var n = 0; foreach (var x in t.Where(i => i > 1)) n += x; return n + t.Select(i => i + 1).OrderBy(i => i).ToList().Count; }")]
    [InlineData("int U(HashSet<int> t, Dictionary<string, int> d) { t.UnionWith(d.Values); return t.Sum() + d.Values.Max(); }")]
    [InlineData("int U(IEnumerable<int> t) { foreach (var x in t) return x; return t.Sum(); }")]
    [InlineData("void U(IDisposable t) { using (t) { } t.Dispose(); }")]
    [InlineData("string U(IFormattable t, object o) => $\"{t} {o}\";")]
    [InlineData("object U(List<int> t) { t.Sort(); return t.OrderBy(n => n).ToList(); }")]
    [InlineData("async Task U() { var t = await V(); }\n    [ServerAction] public async Task<Cursor> V() => new Cursor();")]
    [InlineData("[ServerAction] public int U() => new All().Sum();")]
    [InlineData("void U() { using var t = new Free(); }")]
    public void TheCodeBesideAContractThatStays_IsFree(string use)
    {
        foreach (var inAProject in new[] { false, true })
        {
            using var solution = new Solution();

            var built = BuildUse(solution, "public interface IRows : IEnumerable<int> { System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); } "
                + $"public interface IAll : IEnumerable<int> {{ {Sequence} }} "
                + "public interface ICursor : IEnumerator<int> { object System.Collections.IEnumerator.Current => 1; void System.Collections.IEnumerator.Reset() { } void IDisposable.Dispose() { } } "
                + $"public interface IText : IFormattable, IComparable<int>, IDisposable {{ {Text} int IComparable<int>.CompareTo(int o) => 1; void IDisposable.Dispose() {{ }} }} "
                + "public interface IOne : IDisposable { void IDisposable.Dispose() { } }",
                "public class Mine : Vault.IRows { public IEnumerator<int> GetEnumerator() { yield return 1; } } public class All : Vault.IAll { } "
                + "public class Cursor : Vault.ICursor { public int Current => 1; public bool MoveNext() => false; } public class Texts : Vault.IText { } "
                + "public class Free : Vault.IOne { public void Dispose() { } }", use, inAProject);

            built.Failed.Should().BeFalse(built.Errors);
        }
    }

    /// <summary>What the browser never calls for itself is no contract a type leaves on the server: the non-generic walk of a type that
    /// has the generic one, whose usual line a kept interface writes, and a static member, which only a type parameter reaches.</summary>
    [Theory]
    [InlineData("IEnumerable<int> { System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }",
        "public IEnumerator<int> GetEnumerator() { yield return 1; }", "int U() => new T().Sum();")]
    [InlineData("IEnumerator<int> { object System.Collections.IEnumerator.Current => Current; }",
        "public int Current => 1; public bool MoveNext() => false; public void Reset() { } public void Dispose() { }", "bool U() => new T().MoveNext();")]
    [InlineData("IParsable<T> { static T IParsable<T>.Parse(string s, IFormatProvider? by) => new(); static bool IParsable<T>.TryParse(string? s, IFormatProvider? by, out T read) { read = new(); return true; } }",
        "public int N => 1;", "int U() => new T().N;")]
    public void WhatTheBrowserNeverCallsForItself_IsNotLeft(string contract, string own, string use)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, $"public interface IA : {contract}", $"public class T : Vault.IA {{ {own} }}", use, inAProject: false);

        built.Errors.Should().NotContain("EQ2010");
    }

    /// <summary>An interface the app writes in a namespace of .NET's is the app's: its members are asked where client code calls them.</summary>
    [Theory]
    [InlineData("object U() => new T();", false)]
    [InlineData("void U(IMine t) => t.Go();", true)]
    public void AnInterfaceTheAppWritesInSystem_IsNoneOfDotNets(string use, bool refused)
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Mine.cs", "namespace System;\npublic interface IMine { void Go(); }\n"),
            ("Model/Kept.cs", $"{Head}[ServerOnly] public class Vault {{ public interface IA : IMine {{ void IMine.Go() {{ }} }} }}\n"),
            ("Model/Takers.cs", $"{Head}public class T : Vault.IA {{ }}\n"),
            ("Screens/Home.cs", Page("Text(\"x\")", use)),
        ]);

        var built = solution.Build();

        if (!refused) built.Failed.Should().BeFalse(built.Errors);
        else OneRefusal(built, "Home.cs(8,").Should().Contain("'System.IMine.Go' may reach 'Shared.Model.Vault.IA.Go'");
    }

    /// <summary>A partial record says what it stands on in any of its declarations, one that holds nothing else among them, which
    /// has no module of its own. The one that has it is asked for them all.</summary>
    [Theory]
    [InlineData("public partial record T { public int N; }", "public partial record T : Vault.IA { }", "One.cs(6,", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData("public partial record T : Vault.IA { }", "public partial record T { public int N; }", "Two.cs(6,", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData("public partial record T { public int N; }", "public partial record T : Vault.Base { }", "One.cs(6,", "stands on 'Shared.Model.Vault.Base'")]
    [InlineData("public partial record T : Vault.Base { }", "public partial record T { public int N; }", "Two.cs(6,", "stands on 'Shared.Model.Vault.Base'")]
    [InlineData("public partial record T { public int N; } public partial record T : Vault.IA { }", "", "One.cs(6,", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    public void APartialRecord_IsAskedWhicheverOfItsDeclarationsSaysSo(string one, string two, string at, string refused)
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Kept.cs", $"{Head}[ServerOnly] public class Vault {{ public record Base {{ public int B; }} public interface IA : IDisposable {{ void IDisposable.Dispose() {{ }} }} }}\n"),
            ("Model/One.cs", $"{Head}{one}\n"),
            ("Model/Two.cs", $"{Head}{two}\n"),
            ("Screens/Home.cs", Page("Text(\"x\")", "object U() => new T();")),
        ]);

        OneRefusal(solution.Build(), at).Should().Contain(refused);
    }

    /// <summary>A static one is reached through a type parameter alone, which is refused for every interface's already, and once.</summary>
    [Fact]
    public void AStaticDefaultOfAKeptInterface_IsRefusedAsEveryInterfacesIs()
    {
        using var solution = new Solution();

        var built = BuildUse(solution, "public interface IA { static virtual string Go() => \"s\"; }", Crossing,
            "string U<X>() where X : IB => X.Go();", inAProject: false);

        built.Errors.Split('\n').Where(line => line.Contains("error ")).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2018").And.Contain("Home.cs(8,");
    }

    /// <summary>What the type that crosses answers by itself, or what no such type can be, builds as before.</summary>
    [Theory]
    [InlineData("string Go();", "public interface IB : Vault.IA { } public class T : IB { public string Go() => \"mine\"; }", "string U(IB t) => t.Go();")]
    [InlineData("string Go() => \"s\";", "public interface IB : Vault.IA { } public class T : IB { public string Go() => \"mine\"; }", "string U(IB t) => t.Go();")]
    [InlineData("string Go => \"s\";", "public interface IB : Vault.IA { } public class T : IB { public string Go => \"mine\"; }", "string U(IB t) => t.Go;")]
    [InlineData("string Go() => \"s\";", "public class T : Vault.IA { public string Go() => \"mine\"; } public class V : Vault.IA { }", "string U(T t) => t.Go();")]
    [InlineData("string Go() => \"s\";", "public interface IB : Vault.IA { } public interface IC : Vault.IA { } public class T : IB { public string Go() => \"mine\"; } public class V : IC { }", "string U(IB t) => t.Go();")]
    [InlineData("string Go => \"s\";", "public interface IB : Vault.IA { } public interface IC : Vault.IA { } public class T : IB { public string Go => \"mine\"; } public class V : IC { }", "string U(IB t) => t.Go;")]
    [InlineData("string this[int i] => \"s\";", "public interface IB : Vault.IA { } public interface IC : Vault.IA { } public class T : IB { public string this[int i] => \"mine\"; } public class V : IC { }", "string U(IB t) => t[1];")]
    [InlineData("string Go() => \"s\";", "public interface IB : Vault.IA { string Mine(); } public class T : IB { public string Mine() => \"mine\"; }", "string U(IB t) => t.Mine();")]
    [InlineData("string Go() => \"s\";", Crossing, "[ServerOnly] string U(IB t) => t.Go();")]
    [InlineData("string Go() => \"s\";", Crossing, "[ServerAction] public string U() => ((IB)new T()).Go();")]
    [InlineData("string Go() => \"s\";", Crossing, "string U(IB t) => nameof(t.Go);")]
    [InlineData("static virtual string Go() => \"s\";", Implementing, "string U(T t) => t.ToString()!;")]
    // A range that needs no count reads none, and a count the type answers is its own.
    [InlineData("int Count => 1;", Sliced, "string U(IB t) => t[0..1];")]
    [InlineData("string this[int i] => \"s\"; int Count => 1;", "public interface IB : Vault.IA { } public class T : IB { public int Count => 2; public string this[int i] => \"x\"; }", "string U(IB t) => t[^1];")]
    [InlineData("string Go { get => \"s\"; set { } }", "public class T : Vault.IA { public string Go { get; set; } = \"\"; } public class Holder { public T B { get; } = new T(); }", "object U() => new Holder { B = { Go = \"x\" } };")]
    [InlineData("string Go() => \"s\";", "public class T : Vault.IA { } public class Other : IFormattable { public string ToString(string? f, IFormatProvider? p) => \"x\"; }", "string U<X>(X t) where X : Other => $\"{t}\";")]
    public void WhatATypeAnswersByItself_AndServerCode_AreFree(string member, string takers, string use)
    {
        foreach (var inAProject in new[] { false, true })
        {
            using var solution = new Solution();

            var built = BuildUse(solution, $"public interface IA {{ {member} }}", takers, use, inAProject);

            built.Failed.Should().BeFalse(built.Errors);
        }
    }

    /// <summary>A member of a generic type is one member, however it is closed where it is used.</summary>
    [Fact]
    public void AMemberOfAGenericTypeThatStays_IsNamedOnce()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Kept.cs", $$"""{{Head}}[ServerOnly] public class Vault<X> { public interface IA { string Go() => "s"; } } public interface IB : Vault<int>.IA { } public class T : IB { }"""),
            ("Screens/Home.cs", Page("Text(\"x\")", "string U(IB t) => t.Go();")),
        ]);

        OneRefusal(solution.Build(), "Home.cs(8,").Should().Contain("'Shared.Model.Vault<int>.IA.Go' is declared in a type that stays on the server");
    }

    /// <summary>The text of a resource class that stays is in no catalog, whichever way the page reads it.</summary>
    [Theory]
    [InlineData("internal", "Strings", "string U() => Strings.Key;", true)]
    [InlineData("internal", "Strings", "string U(int n) => string.Format(Strings.Key, n);", true)]
    [InlineData("[ServerOnly] public", "Strings", "string U() => Strings.Key;", false)]
    [InlineData("[ServerOnly] public", "Strings", "string U(int n) => string.Format(Strings.Key, n);", false)]
    public void TheTextOfAResourceClassThatStays_IsInNoCatalog(string declared, string named, string use, bool crosses)
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories + "global using eQuantic.UI.Primitives;\n", files:
        [
            ("Model/Strings.Designer.cs", SharedLibrary.Designer("Shared.Model", "Key").Replace("internal class", $"{declared} class")),
            ("Model/Strings.resx", SharedLibrary.Resx(("Key", "way-a-stays {0}"))),
            ("Screens/Home.cs", Page("Text(\"x\")", use)),
        ]);

        var built = solution.Build();

        var catalog = Directory.EnumerateFiles(built.OutputDirectory, "neutral.json", SearchOption.AllDirectories).Select(File.ReadAllText);
        string.Concat(catalog).Contains("way-a-stays", StringComparison.Ordinal).Should().Be(crosses, built.Errors);
        if (crosses) built.Failed.Should().BeFalse(built.Errors);
        else OneRefusal(built, "Home.cs(8,").Should().Contain($"'Shared.Model.{named}' never reaches the browser");
    }

    /// <summary>What C# copies to the caller, or what is a name and a number and no code, crosses as a constant does: the
    /// default of a parameter, and an enum's members.</summary>
    [Theory]
    [InlineData("public interface IA { string Go(string s = \"way-a-crosses\"); }", "public interface IB : Vault.IA { } public class T : IB { public string Go(string s) => s; }",
        "string U(IB t) => t.Go();", "way-a-crosses")]
    [InlineData("public enum Mode { Low, Kept = 5 }", "public class T { public Vault.Mode M; }", "string U(T t) => $\"{t.M}\";", "Kept")]
    public void AParametersDefaultAndAnEnum_CrossAsAConstantDoes(string kept, string takers, string use, string held)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, kept, takers, use, inAProject: false);

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain(held);
    }

    /// <summary>A record over one a type keeps: handed arguments, C# names the base where they stand, and handed none nothing
    /// names it, and the twin crossed with none of its base's members.</summary>
    [Theory]
    [InlineData("public record Base { public string Go() => \"way-a-stays\"; }", "public record T(int C) : Vault.Base;")]
    [InlineData("public record Base { public string Go() => \"way-a-stays\"; }", "public record T : Vault.Base { public int C { get; init; } }")]
    [InlineData("public record Base(int C) { public string Go() => \"way-a-stays\"; }", "public record T(int C) : Vault.Base(C);")]
    // What the page then calls of the base is no second mistake.
    [InlineData("public record Base { public string Go() => \"way-a-stays\"; }", "public record T(int C) : Vault.Base;", "int U(T t) => t.C + t.Go().Length;")]
    public void ARecordOverOneATypeKeeps_IsRefusedWhereItIsDeclared(string kept, string record, string use = "int U(T t) => t.C;")
    {
        using var solution = new Solution();

        var built = BuildUse(solution, kept, record, use, inAProject: false);

        built.Modules.Should().NotContain(module => built.Module(module)!.Contains("way-a-stays"));
        OneRefusal(built, "Takers.cs(6,").Should().Contain("Vault.Base'").And.Contain("never reaches the browser");
    }

    /// <summary>A component over one a type keeps is refused once, where it is declared.</summary>
    [Fact]
    public void AComponentOverOneATypeKeeps_IsRefusedOnce()
    {
        using var solution = new Solution();

        var built = BuildUse(solution, "public abstract class Base : StatelessComponent { public string Go() => \"way-a-stays\"; }",
            "public class T : Vault.Base { public override VisualNode Build(ComponentContext context) => Text(\"x\"); }", "VisualNode U() => new T();", inAProject: false);

        built.Modules.Should().NotContain(module => built.Module(module)!.Contains("way-a-stays"));
        OneRefusal(built, "Takers.cs(6,").Should().Contain("Vault.Base'").And.Contain("never reaches the browser");
    }

    /// <summary>A class over one declared inside a type that stays extends a class no module holds: it is refused where client
    /// code names it, as a class over a package's is, and server code names it freely.</summary>
    [Theory]
    [InlineData("int U() => new T().N;", true)]
    [InlineData("string U() => new T().Go();", true)]
    [InlineData("int U() => new Under().N;", true)]
    [InlineData("[ServerAction] public int U() => new T().N;", false)]
    public void AClassOverOneATypeKeeps_IsRefusedWhereItIsNamed(string use, bool refused)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, "public class Base { public string Go() => \"way-a-stays\"; }",
            "public class T : Vault.Base { public int N => 1; } public class Under : T { }", use, inAProject: false);

        built.Modules.Should().NotContain(module => built.Module(module)!.Contains("way-a-stays"));
        if (!refused) built.Failed.Should().BeFalse(built.Errors);
        else OneRefusal(built, "Home.cs(8,").Should().Contain("stands on 'Shared.Model.Vault.Base', which never reaches the browser");
    }

    /// <summary>A glyph is written where it is named, its initializer read off the class that declares it, and a class that
    /// stays keeps it: the class is refused there. A constant is C#'s own to copy, and is its value.</summary>
    [Theory]
    [InlineData("public static readonly IconGlyph G = new(\"wave\", \"way-a-stays\");", "VisualNode U() => Icon(Vault.G);", true)]
    [InlineData("public static IconGlyph G => new(\"wave\", \"way-a-stays\");", "VisualNode U() => Icon(Vault.G);", true)]
    [InlineData("public const string G = \"way-a-crosses\";", "VisualNode U() => Text(Vault.G);", false)]
    public void AGlyphOfAClassThatStays_StaysWithIt(string member, string use, bool refused)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, member, "", use, inAProject: false);

        built.Modules.Should().NotContain(module => built.Module(module)!.Contains("way-a-stays"));
        if (refused) OneRefusal(built, "Home.cs(8,").Should().Contain("'Shared.Model.Vault' never reaches the browser");
        else built.Failed.Should().BeFalse(built.Errors);
    }

    /// <summary>A member of a class a type keeps, read off a class over it that a parameter holds: nothing names a class the
    /// build writes no module for, and the member is what is refused. A property is what the server sent, and is read as any, and so
    /// is what the class declares itself.</summary>
    [Theory]
    [InlineData("string U(T t) => t.Go();", "Go")]
    [InlineData("int U(T t) => t.F;", "F")]
    [InlineData("Func<string> U(T t) => t.Go;", "Go")]
    [InlineData("string U(Under t) => t.Go();", "Go")]
    [InlineData("string U<TT>(TT t) where TT : T => t.Go();", "Go")]
    [InlineData("string U(T t) => t[0];", "this[]")]
    [InlineData("string U(T t) => t[^1];", "this[]")]
    [InlineData("string U(T t) => t[1..];", "Slice")]
    [InlineData("string U<TT>(TT t) where TT : Under => t[0];", "this[]")]
    [InlineData("int U<TT>(TT t) where TT : T => t.N;", null)]
    [InlineData("string U(T t) => t.P;", null)]
    [InlineData("void U(T t) => t.P = \"x\";", null)]
    [InlineData("bool U(T t) => t is { P: \"x\" };", null)]
    [InlineData("int U(T t) => t.N;", null)]
    public void AMemberOfABaseATypeKeeps_IsRefusedWhereItIsRead(string use, string? member)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, "public class Base { public string Go() => \"way-a-stays\"; public string P { get; set; } = \"\"; public int F; public int Count => 1; public string this[int i] => \"way-a-stays\"; public string Slice(int from, int count) => \"way-a-stays\"; }",
            "public class T : Vault.Base { public int N => 1; } public class Under : T { }", use, inAProject: false);

        built.Modules.Should().NotContain(module => built.Module(module)!.Contains("way-a-stays"));
        if (member is null) built.Failed.Should().BeFalse(built.Errors);
        else OneRefusal(built, "Home.cs(8,").Should().Contain($"'Shared.Model.Vault.Base.{member}' never reaches the browser");
    }

    private const string Prefetching = "\npublic sealed class Held : StatefulComponent, IServerPrefetch {\n@\npublic Task PrefetchAsync(IServiceProvider services, "
        + "System.Threading.CancellationToken cancellationToken) { t = new T { N = 1 }; return Task.CompletedTask; }\nstring Use() { # } "
        + "public override VisualNode Build(ComponentContext context) => Text(Use()); }";
    private const string Disposed = "public interface IA : IDisposable { void IDisposable.Dispose() { } }";

    /// <summary>
    /// The browser makes a class of the app's again on what the server sent, where it runs the class's code, and no expression
    /// names the class then: it is refused at the member that holds it, once however it is used, and not where the value crosses
    /// as the data it is.
    /// </summary>
    [Theory]
    [InlineData(Disposed, "Vault.IA", "T? t;", "((IDisposable)t!).Dispose(); return \"\";", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData(Disposed, "Vault.IA", "T? t;", "IDisposable d = t!; d.Dispose(); return \"\";", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData(Disposed, "Vault.IA", "T? t;", "return t!.Twice().ToString();", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData(Disposed, "Vault.IA", "T? t { get; set; }", "return t!.Twice().ToString();", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData(Disposed, "Vault.IA", "T? t; List<T> all = new();", "return all[0].Twice().ToString();", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData(Disposed, "Vault.IA", "T? t;", "using (t) { } return \"\";", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData(Disposed, "Vault.IA", "T? t;", "using var d = t; return \"\";", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'")]
    [InlineData("public interface IA : IEquatable<T> { bool IEquatable<T>.Equals(T? o) => true; }", "Vault.IA", "T? t; List<T> all = new();",
        "return all.Contains(t!) ? \"a\" : \"b\";", "has 'System.IEquatable<Shared.Model.T>.Equals' only from 'Shared.Model.Vault.IA'")]
    [InlineData("public interface IA : IEnumerable<int> { IEnumerator<int> IEnumerable<int>.GetEnumerator() { yield return 1; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => null!; }",
        "Vault.IA", "T? t;", "return t!.Sum().ToString() + string.Join(\",\", t!);", null)]
    [InlineData("public interface IA : IFormattable { string IFormattable.ToString(string? f, IFormatProvider? p) => \"\"; }", "Vault.IA", "T? t;",
        "return $\"{t:x}\";", "has 'System.IFormattable.ToString' only from 'Shared.Model.Vault.IA'")]
    [InlineData("public class Base { }", "Vault.Base", "T? t;", "return t!.Twice().ToString();", "'Shared.Model.T' stands on 'Shared.Model.Vault.Base'")]
    // Where the code says it, the class by its name or the member of the base, it is told there and not again.
    [InlineData(Disposed, "Vault.IA", "T? t;", "return (new T().N + t!.Twice()).ToString();", "has 'System.IDisposable.Dispose' only from 'Shared.Model.Vault.IA'", 10)]
    [InlineData("public class Base { public string Go() => \"\"; }", "Vault.Base", "T? t;", "return t!.Go();", "'Shared.Model.Vault.Base.Go' never reaches the browser", 10)]
    [InlineData(Disposed, "Vault.IA", "T? t;", "return t!.N.ToString();", null)]
    [InlineData("public class Base { }", "Vault.Base", "T? t;", "return t!.N.ToString();", null)]
    [InlineData("public class Base { public int P { get; set; } }", "Vault.Base", "T? t;", "return t!.P.ToString();", null)]
    public void AClassTheBrowserMakesAgainOnWhatTheServerSent_IsRefusedWhereItIsHeld(string kept, string over, string held, string use, string? refused, int line = 8)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, kept, $"public class T : {over} {{ public int N {{ get; set; }} public int Twice() => N * 2; }} "
            + Prefetching.Replace("@", held).Replace("#", use), "", inAProject: false);

        if (refused is null) built.Errors.Should().NotContain("error EQ");
        else OneRefusal(built, $"Takers.cs({line},").Should().Contain(refused);
    }

    /// <summary>The same of what a Server Action answers, refused at the type it returns.</summary>
    [Theory]
    [InlineData(Disposed, "Vault.IA", "Task<T>", "(await Load()).Twice()", "Shared.Model.T' has 'System.IDisposable.Dispose' only from")]
    [InlineData(Disposed, "Vault.IA", "Task<List<T>>", "(await Load())[0].Twice()", "Shared.Model.T' has 'System.IDisposable.Dispose' only from")]
    [InlineData("public class Base { }", "Vault.Base", "Task<T>", "(await Load()).Twice()", "'Shared.Model.T' stands on 'Shared.Model.Vault.Base'")]
    [InlineData(Disposed, "Vault.IA", "Task<T>", "(await Load()).N", null)]
    public void AClassTheBrowserMakesAgainOnWhatAnActionAnswers_IsRefusedWhereItIsReturned(string kept, string over, string answer, string use, string? refused)
    {
        using var solution = new Solution();

        var built = BuildUse(solution, kept, $"public class T : {over} {{ public int N {{ get; set; }} public int Twice() => N * 2; }}",
            $"[ServerAction] public {answer} Load() => throw new Exception(); int n; async void U() => n = {use};", inAProject: false,
            drawn: "Button(\"x\", onPressed: U)");

        if (refused is null) built.Failed.Should().BeFalse(built.Errors);
        else OneRefusal(built, "Home.cs(8,").Should().Contain(refused);
    }

    /// <summary>
    /// A contract of .NET's the browser never calls for itself is called where the code says so, as one of the app's: a type that
    /// has it only from a kept interface is made and used freely, and the call that would reach the member is what is refused.
    /// </summary>
    [Theory]
    [InlineData("ICloneable", "object ICloneable.Clone() => 1;", "object U(ICloneable t) => t.Clone();", "System.ICloneable.Clone")]
    [InlineData("IProgress<int>", "void IProgress<int>.Report(int n) { }", "void U(IProgress<int> t) => t.Report(1);", "System.IProgress<int>.Report")]
    [InlineData("IObserver<int>", "void IObserver<int>.OnNext(int n) { } void IObserver<int>.OnCompleted() { } void IObserver<int>.OnError(Exception e) { }",
        "void U(IObserver<int> t) => t.OnNext(1);", "System.IObserver<int>.OnNext")]
    [InlineData("System.Collections.IStructuralEquatable", "bool System.Collections.IStructuralEquatable.Equals(object? o, System.Collections.IEqualityComparer c) => true; "
        + "int System.Collections.IStructuralEquatable.GetHashCode(System.Collections.IEqualityComparer c) => 1;",
        "bool U(System.Collections.IStructuralEquatable t) => t.Equals(1, null!);", "System.Collections.IStructuralEquatable.Equals")]
    public void AContractTheBrowserNeverCallsForItself_IsAskedWhereTheCodeCallsIt(string contract, string member, string call, string asked)
    {
        foreach (var taker in new[] { "public class T : Vault.IA { public int N => 1; }", "public record T(int N = 1) : Vault.IA;" })
        {
            using var free = new Solution();
            using var called = new Solution();
            var kept = $"public interface IA : {contract} {{ {member} }}";

            var made = BuildUse(free, kept, taker, "int U() => new T().N;", inAProject: false);
            made.Failed.Should().BeFalse(made.Errors);
            OneRefusal(BuildUse(called, kept, taker, call, inAProject: false), "Home.cs(8,").Should().Contain($"'{asked}' may reach 'Shared.Model.Vault.IA.");
        }
    }

    /// <summary>Nor is a contract .NET's for the namespace it is in: one the app writes in <c>System.Collections.Generic</c> is
    /// called where the app calls it.</summary>
    [Fact]
    public void AContractTheAppWritesInANamespaceOfDotNets_IsTheApps()
    {
        using var free = new Solution();
        using var called = new Solution();
        Built With(Solution solution, string use) => solution.App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Mine.cs", "namespace System.Collections.Generic;\n\npublic interface IMine { int Go(); }\n"),
            ("Model/Kept.cs", $"{Head}[ServerOnly] public class Vault {{ public interface IA : IMine {{ int IMine.Go() => 1; }} }}\n"),
            ("Model/Takers.cs", $"{Head}public class T : Vault.IA {{ public int N => 1; }}\n"),
            ("Screens/Home.cs", Page("Text(\"x\")", use)),
        ]).Build();

        var made = With(free, "int U() => new T().N;");
        made.Failed.Should().BeFalse(made.Errors);
        OneRefusal(With(called, "int U(IMine t) => t.Go();"), "Home.cs(8,").Should().Contain("'System.Collections.Generic.IMine.Go' may reach 'Shared.Model.Vault.IA.");
    }

    /// <summary>What a nested component is declared in, which crosses. <c>@</c> is where it stands.</summary>
    private static readonly Dictionary<string, (string Declared, string Named)> Around = new()
    {
        ["a class"] = ("public partial class Outer { @ }", "Outer"),
        ["a static class"] = ("public static partial class Outer { @ }", "Outer"),
        ["a record"] = ("public partial record Outer(int N) { @ }", "Outer"),
        ["an interface"] = ("public partial interface Outer { @ }", "Outer"),
        ["a component"] = ("public partial class Outer : StatelessComponent { @ public override VisualNode Build(ComponentContext context) => Text(\"x\"); }", "Outer"),
        ["a type of a type"] = ("public class Out { public partial class Outer { @ } }", "Out.Outer"),
    };

    private const string Draws = "public override VisualNode Build(ComponentContext context) => Text(\"way-a-stays\");";

    /// <summary>How the component is kept, and what stands beside it.</summary>
    private static readonly Dictionary<string, (string Declared, string Beside)> KeptInside = new()
    {
        ["by nothing"] = ($"public class Inner : StatelessComponent {{ {Draws} }}", ""),
        ["by the mark"] = ($"[ServerOnly] public class Inner : StatelessComponent {{ {Draws} }}", ""),
        ["by an alias"] = ($"[Keep] public class Inner : StatelessComponent {{ {Draws} }}", ""),
        ["by an alias, with state"] = ($"[Keep] public class Inner : StatefulComponent {{ int n; {Draws} }}", ""),
        ["by an alias, a page"] = ($"[Keep] [Page(\"/inner\")] public class Inner : StatelessComponent {{ {Draws} }}", ""),
        ["on another declaration"] = ($"[ServerOnly] public partial class Inner {{ }} public partial class Inner : StatelessComponent {{ {Draws} }}", ""),
        ["by a class it derives from"] = ($"public class Inner : Root {{ {Draws} }}", "[ServerOnly] public abstract class Root : StatelessComponent { } "),
        ["by an alias, a static class"] = ("[Keep] public static class Inner { public static string Go() => \"way-a-stays\"; }", ""),
    };

    public static TheoryData<string, string> EachNestedComponent()
    {
        var data = new TheoryData<string, string>();
        foreach (var around in Around.Keys)
            foreach (var kept in KeptInside.Keys) data.Add(around, kept);
        return data;
    }

    /// <summary>
    /// A component, and a static class, declared inside a type that crosses and kept itself, whichever way the mark reaches it: it
    /// has no module, and client code that names it is refused. Read off the word on the one declaration, one kept by an alias, on
    /// its other half or through the class it derives from was written whole.
    /// </summary>
    [Theory]
    [MemberData(nameof(EachNestedComponent))]
    public void AComponentInsideATypeThatCrosses_StaysWhenItIsKept(string around, string kept)
    {
        var (outer, named) = Around[around];
        var (inner, beside) = KeptInside[kept];
        var takers = beside + outer.Replace("@", inner);
        var use = kept.EndsWith("a static class", StringComparison.Ordinal) ? $"string U() => {named}.Inner.Go();" : $"VisualNode U() => new {named}.Inner();";
        foreach (var inAProject in new[] { false, true })
        {
            using var solution = new Solution();

            var built = BuildUse(solution, "", takers, use, inAProject);

            var held = built.Modules.Any(module => built.Module(module)!.Contains("way-a-stays"));
            held.Should().Be(kept == "by nothing");
            if (held) built.Failed.Should().BeFalse(built.Errors);
            else OneRefusal(built, "Home.cs(8,").Should().Contain($"'Shared.Model.{named}.Inner' never reaches the browser");
        }

        // Nobody names it: what is written for the app's own components is written for none that stays.
        using var alone = new Solution();
        var unnamed = BuildUse(alone, "", takers, "", inAProject: false);
        unnamed.Errors.Should().NotContain("error EQ");
        unnamed.Modules.Any(module => unnamed.Module(module)!.Contains("way-a-stays")).Should().Be(kept == "by nothing");
    }

    /// <summary>The scan that says which types are modules answers as the parser that writes them: one that called a kept type a
    /// module would have another module import a file nobody wrote.</summary>
    [Theory]
    [MemberData(nameof(EachNestedComponent))]
    public void TheScan_CallsAKeptOneNoModule(string around, string kept)
    {
        var (outer, named) = Around[around];
        var (inner, beside) = KeptInside[kept];
        var compilation = GeneratedProject.Of($"using System;\n{Head}{beside}{outer.Replace("@", inner)}\n", "Takers.cs");
        compilation.GetTypeByMetadataName($"Shared.Model.{named.Replace('.', '+')}+Inner").Should().NotBeNull();

        ComponentDependencyResolver.From(compilation).IsModule($"{named.Replace('.', '$')}$Inner").Should().Be(kept == "by nothing");
    }

    /// <summary>The other half that carries the mark may be in a file of its own, where the one the module is written from says
    /// nothing of it.</summary>
    [Fact]
    public void AComponentKeptInAnotherFile_HasNoModule()
    {
        using var solution = new Solution();

        var built = solution.App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/One.cs", $"{Head}public partial class Outer {{ public partial class Inner : StatelessComponent {{ {Draws} }} }}\n"),
            ("Model/Two.cs", $"{Head}public partial class Outer {{ [ServerOnly] public partial class Inner {{ }} }}\n"),
            ("Screens/Home.cs", Page("Text(\"x\")", "")),
        ]).Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().NotContain(module => built.Module(module)!.Contains("way-a-stays"));
    }

    private static string OneRefusal(Built built, string at)
    {
        var refused = built.Errors.Split('\n').Where(line => line.Contains("error ")).ToList();
        refused.Should().ContainSingle(built.Errors).Which.Should().Contain("error EQ2010").And.Contain(at);
        return refused[0];
    }
}
