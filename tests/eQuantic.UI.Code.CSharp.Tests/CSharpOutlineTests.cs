using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What a file declares, and what of it folds.</summary>
public class CSharpOutlineTests
{
    private static async Task<string> SymbolsAsync(string text)
    {
        var document = CodeDocument.FromText(text);
        var symbols = await new CSharpProject().File("Program.cs").SymbolsAsync(document, default);
        var lines = new List<string>();
        void Say(CodeSymbol symbol, string indent)
        {
            symbol.SelectionRange.Start.Should().Match<CodePosition>(at => at.CompareTo(symbol.Range.Start) >= 0 && at.CompareTo(symbol.Range.End) <= 0);
            lines.Add($"{indent}{symbol.Kind} {symbol.Name}{(symbol.Detail is null ? "" : $" [{symbol.Detail}]")} @{document.TextIn(symbol.SelectionRange)}{(symbol.Deprecated ? " deprecated" : "")}");
            foreach (var child in symbol.Children) Say(child, indent + "  ");
        }
        foreach (var symbol in symbols) Say(symbol, "");
        return string.Join("\n", lines);
    }

    [Fact]
    public async Task TheSymbols_AreEveryDeclaration_UnderTheOneItIsIn() => (await SymbolsAsync("""
        namespace Shapes.Round;

        public record Point(int X, int Y) { public int Sum => X + Y; }
        public class Circle(int radius) : IShape
        {
            private const int Most = 3;
            private int _a, _b;
            public event Action? Changed;
            public Circle() : this(1) { }
            ~Circle() { }
            public double Area(
                int by,
                string name) { int Twice(int of) { int Deep() => 1; return of; } return 1; }
            [Obsolete] public int Size { get { int Read() => 1; return Read(); } }
            public int this[int index] => index;
            public static Circle operator +(Circle a, Circle b) => a;
            public static implicit operator Circle(int radius) => new(radius);
            struct Inner { }
        }
        interface IShape { }
        enum Kind { Small, [System.Obsolete("no")] Large }
        delegate void Done(int code);
        record struct Pair(int A);
        static class More { extension(Circle circle) { public int Twice() => 2; } }
        """)).Should().Be("""
        Namespace Shapes.Round @Shapes.Round
          Class Point @Point
            Property X [: int] @X
            Property Y [: int] @Y
            Property Sum [: int] @Sum
          Class Circle @Circle
            Constant Most [: int] @Most
            Field _a [: int] @_a
            Field _b [: int] @_b
            Event Changed [: Action?] @Changed
            Constructor Circle [()] @Circle
            Method ~Circle @Circle
            Method Area [(int by, string name) : double] @Area
              Function Twice [(int of) : int] @Twice
                Function Deep [() : int] @Deep
            Property Size [: int] @Size deprecated
              Function Read [() : int] @Read
            Property this[int index] [: int] @this
            Operator operator + [(Circle a, Circle b) : Circle] @+
            Operator implicit operator Circle [(int radius)] @Circle
            Struct Inner @Inner
          Interface IShape @IShape
          Enum Kind @Kind
            EnumMember Small @Small
            EnumMember Large @Large deprecated
          Class Done [(int code) : void] @Done
          Struct Pair @Pair
            Property A [: int] @A
          Class More @More
            Class extension(Circle circle) @extension
              Method Twice [() : int] @Twice
        """);

    [Fact]
    public async Task AFileThatDoesNotCompile_HasItsSymbols() =>
        (await SymbolsAsync("class P { void M( { int a = ; }\n int B { get; }\nint Twice(int of) => of;")).Should().Contain("Method M").And.Contain("Property B");

    [Fact]
    public async Task AProgramsFunctions_AreSymbols() =>
        (await SymbolsAsync("var a = 1;\nint Twice(int of) => of * 2;\nif (a > 0) { void Deep() { void Deeper() { } } }\nclass P;")).Should().Be(
            "Function Twice [(int of) : int] @Twice\nFunction Deep [() : void] @Deep\n  Function Deeper [() : void] @Deeper\nClass P @P");

    /// <summary>A name is the one C# reads, whatever it is written with.</summary>
    [Fact]
    public async Task AName_IsTheOneTheCodeReads() =>
        (await SymbolsAsync("class @event { int @class; ~@event() { } }")).Should().Be("Class event @@event\n  Field class [: int] @@class\n  Method ~event @@event");

    // ---- folds ------------------------------------------------------------------------------------------

    /// <summary>The lines of <paramref name="text"/> with what folds onto each: how many lines it hides.</summary>
    private static string Folds(string text)
    {
        var document = CodeDocument.FromText(text);
        // As an editor holds them, which keeps one a line and drops those that cross.
        using var ui = new TestUiThread();
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        editor.Folding.Providers.Add(new CSharpProject().File("Program.cs"));
        var answered = false;
        editor.Folding.Changed += () => answered = true;
        editor.Folding.Check();
        ui.Until(() => answered, "the folds");
        return string.Join("\n", editor.Folding.Regions.Select(fold => $"{document.Line(fold.StartLine).Trim()} ⋯ {document.Line(fold.EndLine).Trim()}"));
    }

    [Theory]
    [InlineData("class P\n{\n    void M()\n    {\n        N();\n    }\n}", "class P ⋯ }\nvoid M() ⋯ }")]
    [InlineData("class P {\n    void M() {\n        N();\n    }\n}", "class P { ⋯ }\nvoid M() { ⋯ }")]
    [InlineData("class P\n{\n    void M<T>()\n        where T : class\n    {\n    }\n}", "class P ⋯ }\nwhere T : class ⋯ }")]
    [InlineData("if (a) {\n    N();\n} else {\n    O();\n}", "if (a) { ⋯ N();\n} else { ⋯ }")]
    [InlineData("if (a)\n{\n    N();\n}\nelse\n{\n    O();\n}", "if (a) ⋯ }\nelse ⋯ }")]
    [InlineData("N();\n{\n    O();\n}", "{ ⋯ }")]
    [InlineData("N(x =>\n{\n    O();\n});", "N(x => ⋯ });")]
    [InlineData("N(new A\n{\n    B = 1,\n}, new C\n{\n    D = 2,\n});", "N(new A ⋯ B = 1,\n}, new C ⋯ });")]
    [InlineData("int[] a =\n[\n    1,\n    2,\n];", "int[] a = ⋯ ];")]
    [InlineData("var a = new int[,]\n{\n    {\n        1,\n    },\n    {\n        2,\n    },\n};", "var a = new int[,] ⋯ };\n{ ⋯ },\n{ ⋯ },")]
    [InlineData("var a = \"\"\"\n    one\n    two\n    \"\"\";", "var a = \"\"\" ⋯ \"\"\";")]
    [InlineData("var a = $$\"\"\"\n    one {{b}}\n    two\n    \"\"\";", "var a = $$\"\"\" ⋯ \"\"\";")]
    [InlineData("var a = @\"\n    one\n\";", "var a = @\" ⋯ \";")]
    [InlineData("using System;\nusing System.IO;\nusing System.Linq;\n\nclass P;", "using System; ⋯ using System.Linq;")]
    [InlineData("// one\n// two\n\n// three\nclass P;", "// one ⋯ // two")]
    [InlineData("int a; // one\n// two\n// three\nint b;", "// two ⋯ // three")]
    [InlineData("/* one\n   two */\nclass P;", "/* one ⋯ two */")]
    [InlineData("/// <summary>\n/// One.\n/// </summary>\nclass P;", "/// <summary> ⋯ /// </summary>")]
    [InlineData("#region One\nclass P;\n#endregion\nclass Q;", "#region One ⋯ #endregion")]
    [InlineData("#if ONE\nclass P;\n#elif TWO\nclass Q;\n#else\nclass R;\n#endif", "#if ONE ⋯ class P;\n#elif TWO ⋯ class Q;\n#else ⋯ class R;")]
    [InlineData("switch (a)\n{\n    case 1:\n    case 2:\n        N();\n        break;\n    default:\n        O();\n        break;\n}", "switch (a) ⋯ }\ncase 2: ⋯ break;\ndefault: ⋯ break;")]
    [InlineData("Task.Run(() =>\n{\n    switch (a)\n    {\n        case 1:\n            break;\n    }\n});", "Task.Run(() => ⋯ });\nswitch (a) ⋯ }\ncase 1: ⋯ break;")]
    [InlineData("#region One\n#if X\nclass P;\n#endregion\n#endif", "#if X ⋯ #endregion")]
    [InlineData("var a = b switch\n{\n    1 => 2,\n    _ => 3,\n};", "var a = b switch ⋯ };")]
    [InlineData("class P\n{\n    [Obsolete]\n    [Named(\n        \"a\")]\n    int A\n    {\n        get;\n    }\n}", "class P ⋯ }\n[Named( ⋯ \"a\")]\nint A ⋯ }")]
    // The line that ends a condition names the body under it.
    [InlineData("if (a.Any(x =>\n{\n    return x;\n}))\n{\n    N();\n}", "if (a.Any(x => ⋯ return x;\n})) ⋯ }")]
    [InlineData("foreach (var x in new[]\n{\n    1,\n    2,\n})\n{\n    N();\n}", "foreach (var x in new[] ⋯ 2,\n}) ⋯ }")]
    [InlineData("if (a is P\n    { B: 1 })\n{\n    N();\n}", "{ B: 1 }) ⋯ }")]
    [InlineData("class P\n{\n    P() : base(x =>\n    {\n        N();\n    })\n    {\n        O();\n    }\n}", "class P ⋯ }\nP() : base(x => ⋯ N();\n}) ⋯ }")]
    [InlineData("if (N(x =>\n{\n    M(y =>\n    {\n        O();\n    }); }))\n{\n    Q();\n}", "if (N(x => ⋯ O();\nM(y => ⋯ O();\n}); })) ⋯ }")]
    public void WhatFolds_FoldsOntoTheLineThatNamesIt(string text, string folds) => Folds(text).Should().Be(folds);

    [Theory]
    [InlineData("class P\n{\n    void M()\n    {\n")]
    [InlineData("}\n]\n#endregion\n#endif\n#else\n")]
    [InlineData("")]
    public async Task WhatIsNotClosed_DoesNotFold(string text) =>
        (await new CSharpProject().File("Program.cs").FoldsAsync(CodeDocument.FromText(text), default)).Should().BeEmpty();
}
