using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A body generic over <c>T</c> holds a value of its own under each name where the <c>T</c> is a struct, and shares the object
/// where it is a class (#3363). The body is written once for both, and a member of the constraint's interface that writes the
/// struct changed every name that had it: <c>var g = At; g.Dispose();</c> disposed <c>At</c> too.
/// </summary>
public class GenericCopyConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public interface IStep : IDisposable
        {
            int N { get; set; }
            int Next { get; }
            int this[int by] { get; }
            int Step();
            int Take(IStep other);
            int Twice(int by);
            event Action? Rang;
        }

        public struct Cell : IStep
        {
            public int N { get; set; }
            public event Action? Rang;
            public int Next => ++N;
            public int this[int by] { get { N += by; return N; } }
            public int Step() { N++; return N; }
            public int Take(IStep other) { N = 50; return other.N; }
            public int Twice(int by) => N + by;
            public void Dispose() { N = 9; Rang?.Invoke(); }
        }

        public record struct Stamp(int N) : IStep
        {
            public int N { get; set; } = N;
            public event Action? Rang;
            public int Next => ++N;
            public int this[int by] { get { N += by; return N; } }
            int IStep.Step() { N++; return N; }
            public int Take(IStep other) { N = 50; return other.N; }
            public int Twice(int by) => N + by;
            public void Dispose() { N = 9; Rang?.Invoke(); }
        }

        public readonly struct Still : IStep
        {
            public int N { get => 1; set { } }
            public event Action? Rang { add { } remove { } }
            public int Next => 2;
            public int this[int by] => by;
            public int Step() => 3;
            public int Take(IStep other) => other.N;
            public int Twice(int by) => by;
            public void Dispose() { }
        }

        public class Node : IStep
        {
            public int N { get; set; }
            public event Action? Rang;
            public int Next => ++N;
            public int this[int by] { get { N += by; return N; } }
            public int Step() { N++; return N; }
            public int Take(IStep other) { N = 50; return other.N; }
            public int Twice(int by) => N + by;
            public void Dispose() { N = 9; Rang?.Invoke(); }
        }

        public record Card : IStep
        {
            public int N { get; set; }
            public event Action? Rang;
            public int Next => ++N;
            public int this[int by] { get { N += by; return N; } }
            public int Step() { N++; return N; }
            public int Take(IStep other) { N = 50; return other.N; }
            public int Twice(int by) => N + by;
            public void Dispose() { N = 9; Rang?.Invoke(); }
        }

        public struct Around<T> where T : IStep
        {
            public T Inner;
            public int Count;
            public int Go() => Inner.Step();
            public void Set(int n) { Inner.N = n; }
            public readonly int Peek() => Inner.Step();
        }

        public class Box<T> where T : IStep
        {
            public T At;
            public readonly T Fixed;
            public T Own { get; set; }
            public T[] All;
            public List<T> Listed;
            public static T Shared = default!;
            public Box(T at) { At = at; Fixed = at; Own = at; Shared = at; All = new[] { at, at }; Listed = new List<T> { at }; }

            private static string Said(params int[] seen) => string.Join(",", seen);
            private T Give() => At;
            private static int Ref(ref T one) { one.Step(); return one.Step(); }
            private static int In(in T one) => one.Step() * 10 + one.Step();
            private static int Out(T from, out T one) { one = from; return one.Step(); }
            private static IEnumerable<int> Walk(T one) { yield return one.Step(); yield return one.Step(); }

            public string Local() { var g = At; var n = g.Step(); return Said(At.N, g.N, n); }
            public string Field() { var g = At; var n = At.Step(); return Said(At.N, g.N, n); }
            public string Static() { var g = Shared; var n = Shared.Step(); return Said(Shared.N, g.N, n); }
            public string Element() { var g = All[0]; var n = All[0].Step(); return Said(All[0].N, All[1].N, g.N, n); }
            public string ElementByAKey() { var at = 0; var n = All[at++].Step(); return Said(All[0].N, All[1].N, at, n); }
            public string Property() { var n = Own.Step(); n = n * 10 + Own.Step(); return Said(Own.N, n); }
            public string ReadOnly() { var n = Fixed.Step(); n = n * 10 + Fixed.Step(); return Said(Fixed.N, n); }
            public string Item() { var n = Listed[0].Step(); n = n * 10 + Listed[0].Step(); return Said(Listed[0].N, n); }
            public string Answer() { var n = Give().Step(); n = n * 10 + Give().Step(); return Said(At.N, n); }
            public string Parameter() { var g = At; return Said(Of(g), g.N, At.N); int Of(T one) => one.Step() + one.Step(); }
            public string Setter() { var g = At; g.N = 5; return Said(At.N, g.N); }
            public string Compound() { var g = At; g.N += 5; var n = g.N++; return Said(At.N, g.N, n); }
            public string Getter() { var g = At; var n = g.Next * 10 + g.Next; return Said(At.N, g.N, n); }
            public string Indexer() { var g = At; var n = g[3]; return Said(At.N, g.N, n); }
            public string Event() { var g = At; var heard = 0; g.Rang += () => heard++; At.Dispose(); g.Dispose(); return Said(At.N, g.N, heard); }
            public string Interface() { IStep g = At; var n = g.Step(); return Said(At.N, g.N, n); }
            public string Object() { object g = At; var n = ((IStep)g).Step(); return Said(At.N, ((IStep)g).N, n); }
            public string Using() { using (At) { } return Said(At.N); }
            public string UsingNamed() { var n = 0; using (var g = At) { n = g.Step(); } return Said(At.N, n); }
            public string UsingDeclared() { var n = 0; { using var g = At; n = g.Step() + g.Step(); } return Said(At.N, n); }
            public string Loop() { var n = 0; foreach (var one in All) n = n * 100 + one.Step() * 10 + one.Step(); return Said(All[0].N, All[1].N, n); }
            public string ByRef() { var g = At; var n = Ref(ref g); return Said(At.N, g.N, n); }
            public string ByRefOfAField() { var g = At; var n = Ref(ref At); return Said(At.N, g.N, n); }
            public string ByIn() { var g = At; var n = In(in g); return Said(At.N, g.N, n); }
            public string ByOut() { var n = Out(At, out var g); return Said(At.N, g.N, n); }
            public string Lambda() { var g = At; Func<int> step = () => g.Step(); var n = step() * 10 + step(); return Said(At.N, g.N, n); }
            public string Group() { var g = At; Func<int> step = g.Step; var n = step() * 10 + step(); return Said(At.N, g.N, n); }
            public string Guarded() { var g = At; var n = g?.Step() ?? 0; return Said(At.N, g!.N, n); }
            public string GuardedField() { var g = At; var n = At?.Step() ?? 0; return Said(At!.N, g.N, n); }
            public string GuardedElement() { var g = All[0]; var n = All[0]?.Step() ?? 0; return Said(All[0].N, All[1].N, g.N, n); }
            public string GuardedProperty() { var n = Own?.Step() ?? 0; n = n * 10 + (Own?.Step() ?? 0); return Said(Own!.N, n); }
            public string GuardedReadOnly() { var n = Fixed?.Step() ?? 0; n = n * 10 + (Fixed?.Step() ?? 0); return Said(Fixed!.N, n); }
            public string GuardedGetter() { var g = At; var n = (g?.Next ?? 0) * 10 + (g?.Next ?? 0); return Said(At.N, g!.N, n); }
            public string Chosen() { var g = At; var n = (g.N > 0 ? g : At).Step(); return Said(At.N, g.N, n); }
            public string Assigned() { T g; var n = (g = At).Step(); return Said(At.N, g.N, n); }
            public string Matched() { var g = At; var found = g is { Next: 2 }; return Said(At.N, g.N, found ? 1 : 0); }
            public string MatchedField() { var g = At; var found = At is { Next: 2 }; return Said(At.N, g.N, found ? 1 : 0); }
            public string Switched() { var g = At; var found = g switch { { Next: 2 } => 1, _ => 0 }; return Said(At.N, g.N, found); }
            public string Iterated() { var g = At; var n = 0; foreach (var one in Walk(g)) n = n * 10 + one; return Said(At.N, g.N, n); }
            public string Argument() { var g = At; var n = g.Take(g); return Said(At.N, g.N, n); }
            public string Held() { var a = new Around<T> { Inner = At }; var b = a; var n = b.Go(); b.Set(b.Inner.N + 4); return Said(At.N, a.Inner.N, b.Inner.N, n, a.Peek()); }
            public string Kept() { var held = new List<T>(); var g = At; held.Add(g); g.Step(); held.Add(g); g.Step(); return Said(At.N, held[0].N, held[1].N, g.N); }
            public string Stays() { var g = At; return Said(g.Twice(4), At.N, g.N); }
        }

        public static class Asks
        {
            public static T Go<T>(T at) where T : IDisposable { var g = at; g.Dispose(); return at; }
            public static int On<T>(T at) where T : IStep => at.Step() * 10 + at.Step();
            public static int Handed<T>(T at) where T : IStep => On(at) * 100 + at.N;
            public static int Through<T, U>(U at) where T : IStep where U : T { var g = at; g.Step(); return at.N * 10 + g.N; }
            public static int Every<T>(params T[] all) where T : IStep => all[0].Step() + all[1].Step();
            public static int Struct<T>(T at) where T : struct, IDisposable, IStep { var g = at; g.Dispose(); return at.N * 10 + g.N; }
            public static int Maybe<T>(T? at) where T : struct, IStep { var n = (at?.Step() ?? 0) * 10 + (at?.Step() ?? 0); return n * 10 + (at?.N ?? 0); }
            public static int OfAny<T>(T at) { var g = at; return Equals(at, g) ? 1 : 0; }
        }
        """;

    private static readonly string[] Bodies =
    [
        "Local", "Field", "Static", "Element", "ElementByAKey", "Property", "ReadOnly", "Item", "Answer", "Parameter", "Setter", "Compound", "Getter",
        "Indexer", "Event", "Interface", "Object", "Using", "UsingNamed", "UsingDeclared", "Loop", "ByRef", "ByRefOfAField", "ByIn", "ByOut", "Lambda",
        "Group", "Guarded", "GuardedField", "GuardedElement", "GuardedProperty", "GuardedReadOnly", "GuardedGetter", "Chosen", "Assigned", "Matched", "MatchedField", "Switched", "Iterated", "Argument", "Held", "Kept", "Stays",
    ];

    public static TheoryData<string, string, bool> Types()
    {
        var data = new TheoryData<string, string, bool>();
        foreach (var typeAnnotations in new[] { true, false })
        {
            data.Add("Cell", "new Cell { N = 1 }", typeAnnotations);
            data.Add("Stamp", "new Stamp(1)", typeAnnotations);
            data.Add("Still", "new Still()", typeAnnotations);
            data.Add("Node", "new Node { N = 1 }", typeAnnotations);
            data.Add("Card", "new Card { N = 1 }", typeAnnotations);
        }
        return data;
    }

    /// <summary>Each body over a struct, a record struct, a readonly struct, a class and a record class. The object the box was made
    /// from is asked too: C# copied a struct into the box, and shares a class with it.</summary>
    [SkippableTheory]
    [MemberData(nameof(Types))]
    public void ABodyGenericOverItsValue_WritesTheNameItWrites(string type, string made, bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            [.. Bodies.Select(body => (body, $"var one = {made}; var box = new Box<{type}>(one); return box.{body}() + \" \" + one.N;"))]);

    /// <summary>The value a generic method is handed stays the caller's, whoever the method hands it on to.</summary>
    [SkippableTheory]
    [MemberData(nameof(Types))]
    public void AGenericMethod_LeavesTheCallersValue(string type, string made, bool typeAnnotations)
    {
        (string, string)[] cases =
        [
            ("answered back", $"var one = {made}; var back = Asks.Go(one); return $\"{{one.N}} {{back.N}}\";"),
            ("written twice", $"var one = {made}; var n = Asks.On(one); return $\"{{one.N}} {{n}}\";"),
            ("handed on", $"var one = {made}; var n = Asks.Handed(one); return $\"{{one.N}} {{n}}\";"),
            ("held to another type parameter", $"var one = {made}; var n = Asks.Through<IStep, {type}>(one); return $\"{{one.N}} {{n}}\";"),
            ("listed", $"var one = {made}; var n = Asks.Every(one, one); return $\"{{one.N}} {{n}}\";"),
            ("an array's own", $"var all = new[] {{ {made}, {made} }}; var first = all[0]; var n = Asks.Every(all); return $\"{{all[0].N}} {{all[1].N}} {{first.N}} {{n}}\";"),
            ("a type parameter held to nothing", $"var one = {made}; return Asks.OfAny(one);"),
        ];
        (string, string)[] ofStructs =
        [
            ("held to be a struct", $"var one = {made}; var n = Asks.Struct(one); return $\"{{one.N}} {{n}}\";"),
            ("a nullable one", $"{type}? one = {made}; var n = Asks.Maybe(one); return $\"{{one.Value.N}} {{n}} {{Asks.Maybe<{type}>(null)}}\";"),
        ];
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, type is "Node" or "Card" ? cases : [.. cases, .. ofStructs]);
    }

    /// <summary>A library's body is written in the build of the app whose struct stands for its type parameter, and names none of the
    /// app's: what may be written through its constraint is asked of the whole build.</summary>
    [SkippableFact]
    public void ALibrarysBody_LeavesTheAppsStruct()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = new Solution()
            .Library("Common", files: [("Box.cs", Library)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Cases.cs", App)]);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the solution builds and bundles:\n{built.Errors}");

        CasesOfASolution.AssertSameAsDotNet(bun, solution, built, ["AStruct", "AClass"], "Common");
    }

    private const string Library = """
        namespace Common;

        public interface ITurn { int N { get; } void Turn(); }

        public sealed class Box<T> where T : ITurn
        {
            public T At;
            public Box(T at) { At = at; }
            public int Go() { var g = At; g.Turn(); return At.N * 10 + g.N; }
        }
        """;

    private const string App = """
        using Common;
        using eQuantic.UI.Primitives;

        namespace App;

        public struct Wheel : ITurn { public int N { get; private set; } public void Turn() { N++; } }

        public sealed class Knob : ITurn { public int N { get; private set; } public void Turn() { N++; } }

        public static class Cases
        {
            public static string AStruct() => "" + new Box<Wheel>(new Wheel()).Go();

            public static string AClass() => "" + new Box<Knob>(new Knob()).Go();
        }

        public sealed class CasesShown : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(Cases.AStruct() + Cases.AClass(), TypeRole.BodyM);
        }
        """;
}
