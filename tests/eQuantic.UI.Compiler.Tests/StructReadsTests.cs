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

        public struct Board : IRead
        {
            public int Value;
            public int this[int at] { get => Value + at; }
            public int Next => Value + 1;
            public int By(int at) => Value + at;
            public int Taken { get { Value++; return Value; } }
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
            public int Generic() => Of(_board) + Of(new Board { Value = 1 });
            private static int Of<T>(T board) where T : IRead => board.Next;
            public int Each(Board[] all) { var sum = 0; foreach (var one in all) sum += one[1] + one.Next + one.By(2); return sum; }
        }

        public struct Cell
        {
            public static Cell Last;
            public int Value;
            public Cell(int value) { Value = value; Last.Value += value; Last = new Cell { Value = Last.Value }; }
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
}
