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

        public struct Board
        {
            public int Value;
            public int this[int at] { get => Value + at; }
            public int Next => Value + 1;
            public int By(int at) => Value + at;
        }

        public sealed class Reader
        {
            private Board _board;
            public Reader(Board board) { _board = board; }
            public int Indexer(int at) => _board[at] + _board[at + 1];
            public int Getter() => _board.Next + _board.Next;
            public int Method(int at) => _board.By(at) + _board.By(at + 1);
            public int Each(Board[] all) { var sum = 0; foreach (var one in all) sum += one[1] + one.Next + one.By(2); return sum; }
        }
        """;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMemberThatWritesNothing_IsReadWithNoCopy(bool typeAnnotations)
    {
        var module = new ComponentCompiler { TypeAnnotations = typeAnnotations }.CompileSource(Source, "Reads.cs")
            .First(result => result.ComponentName == "Reader").TypeScript;

        Assert.Contains("indexer(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("$clone", module, StringComparison.Ordinal);
        Assert.Contains("for (const one of", module, StringComparison.Ordinal);
    }
}
