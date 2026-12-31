using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A member of a struct that writes nothing is read where the value stands (#2963). A getter, an indexer's accessor and an
/// event's that write their struct are given a copy of it, and a copy made where none is needed answers the same value: no
/// conformance row can see it, and a page that reads a board of cells by its indexer would pay one for each.
/// </summary>
public class StructReadsTests
{
    private const string Source = """
        namespace Reads;

        public interface IRead { int Next { get; } }

        public interface IShown { int Next { get; } int Value { get; } }

        public struct Board : IShown
        {
            public int Value { get; init; }
            private int _taken;
            public int this[int at] { get => Value + at; }
            public int Next => Value + 1;
            public int By(int at) => Value + at;
            public int Taken { get { _taken++; return _taken; } }
            public readonly int Peek() => Taken;
        }

        public sealed class Reader
        {
            private Board _board;
            public Reader(Board board) { _board = board; }
            public int Indexer(int at) => _board[at] + _board[at + 1];
            public int Getter() => _board.Next + _board.Next;
            public int Method(int at) => _board.By(at) + _board.By(at + 1);
            public int ReadOnly() => _board.Peek() + _board.Peek();
            public Board Whole() => _board;
            public int Generic() => Of(_board) + Of(new Board { Value = 1 });
            private static int Of<T>(T board) where T : IShown { var one = board; return one.Next + board.Value; }
            public int Each(Board[] all) { var sum = 0; foreach (var one in all) sum += one[1] + one.Next + one.By(2); return sum; }
        }

        public partial struct Count : IRead
        {
            public int Value;
            public int Next { get { Value++; return Value; } }
            public int Self() => Maker.Of(this);
            public static int By(in Count one) => Maker.Of(one);
            public partial System.Collections.Generic.IEnumerable<int> Many();
            public partial System.Collections.Generic.IEnumerable<int> Many() { Value++; yield return Value; }
            public partial System.Threading.Tasks.Task Put();
            public async partial System.Threading.Tasks.Task Put() { Value++; await System.Threading.Tasks.Task.Yield(); }
        }

        public sealed class Maker
        {
            private Count _count;
            public Maker(int value) { _count = new Count { Value = value }; }
            public static int Of<T>(T count) where T : IRead => count.Next;
            public bool Tested() => new Count { Value = 1 } is { Next: 2 };
            public int Handed() => Of(new Count { Value = 1 });
            public int Listed() => Of(_count);
            public int Walked() { var sum = 0; foreach (var one in _count.Many()) sum += one; return sum; }
            public System.Threading.Tasks.Task Put() => _count.Put();
        }

        public struct Cell
        {
            public static Cell Last;
            public int Value;
            public Cell(int value) { Value = value; Last.Value += value; Last = new Cell { Value = Last.Value }; }
        }

        public struct Boxed
        {
            public static Boxed Last;
            public int Value;
            public object Whole(Boxed next) { Value++; return Last = next; }
        }

        public struct Late
        {
            public static Late Last;
            public int Value;
            public System.Threading.Tasks.Task Put()
            {
                Value++;
                return Run();
                async System.Threading.Tasks.Task Run() { await System.Threading.Tasks.Task.Yield(); Last.Value += 10; }
            }
        }

        public struct Mark
        {
            public static Mark Last;
            public int Value;
            public int Next { get { Value++; return Value; } }
            public void Take(Mark next) { Last = next; Value++; }
            public static int operator -(Mark one, Mark other) => one.Value - other.Value;
        }

        public sealed class Unnamed
        {
            private Mark _own;
            private readonly Mark[] _all;
            public Unnamed(Mark own, Mark[] all) { _own = own; _all = all; }
            public Mark Own() => _own;
            public Mark First() => _all[0];
            public Mark Matched() => this is { _own: var own } ? own : default;
        }

        public sealed class Named
        {
            public Mark Whole() => Mark.Last;
            public Mark Grouped() => (Mark.Last);
            public int Between() => Mark.Last - Mark.Last;
            public bool Stepped() => Mark.Last is { Next: 2 } kept && kept.Value == 2;
        }
        """;

    private static string Module(string name, bool typeAnnotations) =>
        new ComponentCompiler { TypeAnnotations = typeAnnotations }.CompileSource(Source, "Reads.cs")
            .First(result => result.ComponentName == name).TypeScript;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMemberThatWritesNothing_IsReadWithNoCopy(bool typeAnnotations)
    {
        var module = Module("Reader", typeAnnotations);

        Assert.Contains("indexer(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("$clone", module, StringComparison.Ordinal);
        Assert.Contains("for (const one of", module, StringComparison.Ordinal);
    }

    /// <summary>A value just made is nobody else's, so a pattern that writes it asks the value itself, and an iterator and an
    /// async method start from a copy they take, whichever half of a partial one a call names (#2963, #2969). A generic body is
    /// handed what the caller has, and takes the copy itself, where it writes (#3363): the one of the class.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AValueJustMade_IsHandedAsItIs(bool typeAnnotations)
    {
        var module = Module("Maker", typeAnnotations);

        Assert.Contains("count = $eq.structs.own(count), count.next", module, StringComparison.Ordinal);
        Assert.Contains("Maker.of(this._count)", module, StringComparison.Ordinal);
        Assert.Equal(2, module.Split("$eq.structs").Length);
        Assert.DoesNotContain("$clone", module, StringComparison.Ordinal);
    }

    /// <summary>A body whose type parameter no struct of the build is written through is written as it is for a class: over an
    /// interface a struct answers with members that only read, one a class alone answers, a readonly struct, a parameter held to
    /// be a class, and one held to nothing (#3363).</summary>
    [Theory]
    [InlineData("where T : IShown", "var one = held; _ = one.Next; return one.Value;")]
    [InlineData("where T : IKept", "var one = held; one.Put(2); IKept kept = one; kept.Put(3); return 1;")]
    [InlineData("where T : class, IRead", "var one = held; return one.Next;")]
    [InlineData("where T : Head", "var one = held; return one.Next;")]
    [InlineData("", "var one = held; T[] all = [one, held]; return all.Length;")]
    public void ABodyThatCannotWriteItsValue_IsWrittenWithNoCopy(string constraint, string body)
    {
        var module = new ComponentCompiler { TypeAnnotations = false }.CompileSource(Source + $$"""

            public interface IKept { void Put(int value); }
            public class Kept : IKept { public int Value; public void Put(int value) { Value = value; } }
            public readonly struct Still : IKept { public void Put(int value) { } }
            public class Head : IRead { public int Next => 1; }
            public sealed class Asked { public static int Of<T>(T held) {{constraint}} { {{body}} } }
            """, "Reads.cs").First(result => result.ComponentName == "Asked").TypeScript;

        Assert.Contains("static of(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("$clone", module, StringComparison.Ordinal);
        Assert.DoesNotContain("$eq.structs", module, StringComparison.Ordinal);
    }

    /// <summary>The box C# makes of a type parameter's value is a copy where a struct that may stand for it can be written in one: the
    /// body needs no constraint that says so, since a box may be cast to any interface the struct answers. Where no struct of the build
    /// can, the value is handed on as it is, and so is one an <c>init</c> alone writes (#3363).</summary>
    [Theory]
    [InlineData("", "public struct Cell : IStep { public int N; public void Step() { N++; } }", true)]
    [InlineData("where T : INamed", "public struct Cell : IStep, INamed { public int N; public void Step() { N++; } }", true)]
    [InlineData("where T : INamed", "public struct Cell : IStep { public int N; public void Step() { N++; } }", false)]
    [InlineData("where T : class", "public struct Cell : IStep { public int N; public void Step() { N++; } }", false)]
    [InlineData("", "public struct Cell : IStep { public int N; public void Step() { } }", false)]
    [InlineData("", "public readonly struct Cell : IStep { public void Step() { } }", false)]
    [InlineData("", "public struct Cell : IMade { public int N { get; init; } }", false)]
    [InlineData("", "public class Cell : IStep { public int N; public void Step() { N++; } }", false)]
    public void ABoxOfATypeParametersValue_IsACopyWhereAStructMayBeWrittenInIt(string constraint, string type, bool isACopy)
    {
        var module = new ComponentCompiler { TypeAnnotations = false }.CompileSource($$"""
            using eQuantic.UI.Core;
            using eQuantic.UI.Primitives;

            public interface IStep { void Step(); }
            public interface INamed { }
            public interface IMade { int N { get; init; } }
            {{type}}
            public sealed class Asked { public static object Of<T>(T held) {{constraint}} { object kept = held!; return kept; } }
            """, "Boxes.cs").First(result => result.ComponentName == "Asked").TypeScript;

        Assert.Contains("static of(", module, StringComparison.Ordinal);
        Assert.Equal(isACopy, module.Contains("kept = $eq.structs.box(held)", StringComparison.Ordinal));
        Assert.Equal(isACopy, module.Contains("$eq.structs", StringComparison.Ordinal));
    }

    /// <summary>A loop's variable and a <c>using</c>'s are assigned where the body writes the value they hold, by a setter, a step, an event
    /// or behind a <c>?.</c> as much as by a call, and are constants anywhere else (#3363).</summary>
    [Theory]
    [InlineData("foreach (var one in all) one.N = 5;", "for (let one of")]
    [InlineData("foreach (var one in all) one.N++;", "for (let one of")]
    [InlineData("foreach (var one in all) one.Rang += by;", "for (let one of")]
    [InlineData("foreach (var one in all) one?.Step();", "for (let one of")]
    [InlineData("foreach (var one in all) one.Step();", "for (let one of")]
    [InlineData("foreach (var (one, _) in new[] { (all[0], 1) }) one.N = 5;", "for (let [one")]
    [InlineData("foreach (var one in all) _ = one.N;", "for (const one of")]
    [InlineData("using (var one = all[0]) one.N = 5;", "let one = ")]
    [InlineData("using (var one = all[0]) _ = one.N;", "const one = ")]
    public void AVariableCSharpRefusesToAssign_IsOneOfItsOwnWhereItsValueIsWritten(string body, string declared)
    {
        var module = new ComponentCompiler { TypeAnnotations = false }.CompileSource($$"""
            using System;
            using System.Collections.Generic;
            using eQuantic.UI.Core;
            using eQuantic.UI.Primitives;

            public interface IStep : IDisposable { int N { get; set; } event Action Rang; void Step(); }
            public struct Cell : IStep { public int N { get; set; } public event Action Rang; public void Step() { N++; } public void Dispose() { } }
            public sealed class Asked { public static void Of<T>(List<T> all, Action by) where T : IStep { {{body}} } }
            """, "Loops.cs").First(result => result.ComponentName == "Asked").TypeScript;

        Assert.Contains(declared, module, StringComparison.Ordinal);
    }

    /// <summary>A setter and an event of the constraint write a struct whose own C# writes the body, and a member that writes it
    /// through a type parameter of the struct's own does too: <c>Around.Go</c>, over the <c>Inner</c> it holds.</summary>
    [Theory]
    [InlineData("public interface ISet { int N { get; set; } } public struct Has : ISet { public int N { get; set; } }",
        "public static void Of<T>(T held) where T : ISet { held.N = 3; }")]
    [InlineData("public interface IRing { event System.Action Rang; } public struct Has : IRing { public event System.Action Rang; }",
        "public static void Of<T>(T held, System.Action by) where T : IRing { held.Rang += by; }")]
    [InlineData("public struct Around<T> where T : IRead { public T Inner; public int Go() => Inner.Next; }",
        "public static int Of(Around<Count> held) => held.Go();")]
    [InlineData("public struct Around<T> where T : IRead { public T Inner; public int Go() => Inner?.Next ?? 0; }",
        "public static int Of(Around<Count> held) => held.Go();")]
    public void AMemberThatWritesTheValueByAnotherWay_IsRunOnACopy(string types, string method)
    {
        var module = new ComponentCompiler { TypeAnnotations = false }.CompileSource(Source + $$"""

            {{types}}
            public sealed class Asked { {{method}} }
            """, "Reads.cs").First(result => result.ComponentName == "Asked").TypeScript;

        Assert.Contains(method.Contains("Of<T>", StringComparison.Ordinal) ? "held = $eq.structs.own(held)" : "held = held.$clone()", module,
            StringComparison.Ordinal);
    }

    /// <summary><c>this</c> and a parameter by reference leave their member as copies, which a generic body they are handed to
    /// takes no second one of.</summary>
    [Fact]
    public void AValueHandedToAGenericBody_IsCopiedOnce()
    {
        var module = Module("Count", typeAnnotations: false);

        Assert.Contains("this.$clone()", module, StringComparison.Ordinal);
        Assert.Contains("one.v.$clone()", module, StringComparison.Ordinal);
        Assert.DoesNotContain("$clone().$clone()", module, StringComparison.Ordinal);
    }

    /// <summary>What an assignment to <c>this</c> by its name answers leaves as a copy, and a box takes no second one of it
    /// (#2962).</summary>
    [Fact]
    public void AValueAssignedByName_IsBoxedAsOneCopy()
    {
        var module = Module("Boxed", typeAnnotations: false);

        Assert.Contains(").$clone()", module, StringComparison.Ordinal);
        Assert.DoesNotContain("$clone().$clone()", module, StringComparison.Ordinal);
    }

    /// <summary>A constructor runs on a value no variable holds yet, so what it writes by a name is never asked whether it is
    /// the one it builds (#2962).</summary>
    [Fact]
    public void AConstructor_AsksOfNoVariableWhetherItIsThis()
    {
        var module = Module("Cell", typeAnnotations: false);

        Assert.Contains("Cell.last.value", module, StringComparison.Ordinal);
        Assert.DoesNotContain("=== this", module, StringComparison.Ordinal);
    }

    /// <summary>What a local function writes past an <c>await</c> is written once the method is done, on whatever the variable
    /// holds by then (#2962).</summary>
    [Fact]
    public void ALocalFunctionThatAwaits_IsNoPartOfTheMember()
    {
        var module = Module("Late", typeAnnotations: false);

        Assert.Contains("Late.last = Late.last.$clone()", module, StringComparison.Ordinal);
        Assert.DoesNotContain("=== this", module, StringComparison.Ordinal);
    }

    /// <summary>Code outside a struct copies what it keeps of the variable the struct's own member writes by name, and of no
    /// other: a member that names one static would make a page copy every element of every array of the type (#2962).</summary>
    [Fact]
    public void AVariableNoMemberNames_IsKeptWithNoCopy()
    {
        var module = Module("Unnamed", typeAnnotations: false);

        Assert.Contains("first(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("$clone", module, StringComparison.Ordinal);
    }

    /// <summary>The variable a member names is copied once where it is kept, in parentheses or where a pattern writes it too, and
    /// not at all by an operator that answers a number of it.</summary>
    [Fact]
    public void AVariableAMemberNames_IsCopiedOnceWhereItIsKept()
    {
        var module = Module("Named", typeAnnotations: false);

        Assert.Contains("return Mark.last?.$clone() ?? null", module, StringComparison.Ordinal);
        Assert.Equal(3, module.Split("$clone").Length - 1);
    }
}
