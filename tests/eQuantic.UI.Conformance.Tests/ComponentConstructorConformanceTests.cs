using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A component that takes its parameters through its constructor, a plain one, one with a default and a
/// <c>params</c> list last, built and read on both sides, in TypeScript and in plain JavaScript, beside a
/// plain class, a record and a method whose parameter lists end the same way. The twin's constructor is
/// a signature the emitter writes by hand, and it wrote <c>tag?: any</c> and <c>size: any = 2</c> into
/// the plain module, which bun refused, so the app's bundle failed on a component that compiles in C#
/// (#1574).
/// </summary>
public class ComponentConstructorConformanceTests
{
    private const string Source = """
        using eQuantic.UI.Primitives;
        public sealed class Tally(string tag, int size = 2, params int[] items) : StatelessComponent
        {
            public string Says() => tag + "|" + size + "|" + items.Length + "|" + string.Join(",", items);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class Badge : StatelessComponent
        {
            private readonly string _label;
            private readonly int[] _counts;
            public Badge(string label, params int[] counts) { _label = label; _counts = counts; }
            public string Says() => _label + "|" + (_counts == null ? "null" : _counts.Length.ToString());
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class Line
        {
            private readonly string _tag;
            private readonly int[] _items;
            public Line(string tag, int size = 2, params int[] items) { _tag = tag + size; _items = items; }
            public string Says() => _tag + "|" + _items.Length;
        }
        public sealed record Row(string Tag, int Size = 2, params int[] Items)
        {
            public string Says() => Tag + Size + "|" + Items.Length;
        }
        public sealed class Marks : StatelessComponent
        {
            private readonly string _tag;
            private readonly int _count;
            public Marks(string tag, params System.ReadOnlySpan<int> items)
            {
                _tag = tag;
                _count = items.Length;
            }
            public string Says() => _tag + "|" + _count;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class Letters : StatelessComponent
        {
            private readonly string _tag;
            private readonly string _marks;
            public Letters(string tag, params System.ReadOnlySpan<char> marks)
            {
                _tag = tag;
                _marks = marks.ToString();
            }
            public string Says() => _tag + "|" + _marks + "|" + _marks.Length;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public static class Sums
        {
            public static string Of(string tag, int size = 2, params int[] items) => tag + size + "|" + items.Length;
        }
        [System.Flags] public enum Edges { None = 0, Top = 1, Bottom = 2, Start = 4 }
        public sealed class Tile(Edges edges = Edges.Top | Edges.Start, string mark = "a\n\"b\\", float most = float.PositiveInfinity) : StatelessComponent
        {
            public string Says() => ((int)edges) + "|" + mark + "|" + (most > 1e30f);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class Rule : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text("rule", TypeRole.BodyM);
        }
        public sealed class Knob : StatefulComponent
        {
            public int Level;
            private int _turns;
            public string Says() => Key + "|" + Level + "|" + _turns;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public abstract class Frame : StatelessComponent { }
        public class Panel : Frame
        {
            public override VisualNode Build(ComponentContext context) => new Text("panel", TypeRole.BodyM);
        }
        public sealed class Side : Panel { }
        public static class AppUI
        {
            public static Rule Rule(string? key = null) => new Rule() { Key = key };
            public static Tally Tally(string tag, int size = 2, int[]? items = null, string? key = null) => new Tally(tag, size, items ?? []) { Key = key };
            public static Marks Marks(string tag, System.ReadOnlySpan<int> items = default, string? key = null) => new Marks(tag, items) { Key = key };
            public static Letters Letters(string tag, System.ReadOnlySpan<char> marks = default, string? key = null) => new Letters(tag, marks) { Key = key };
            public static Tile Tile(Edges edges = (Edges)(5), string mark = "a\n\"b\\", float most = float.PositiveInfinity, string? key = null) => new Tile(edges, mark, most) { Key = key };
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("every parameter passed, the params list as its elements", "return new Tally(\"t\", 3, 4, 5).Says();"),
        ("the default and the params list left out, which .NET passes as an empty array", "return new Tally(\"t\").Says();"),
        ("the params list passed as an array", "return new Tally(\"t\", 3, new[] { 7 }).Says();"),
        ("an explicit constructor ending in params, with none passed", "return new Badge(\"b\").Says();"),
        ("an explicit constructor ending in params, with two passed", "return new Badge(\"b\", 1, 2).Says();"),
        ("null passed for the params list, which C# passes as the array, not inside one", "return new Badge(\"b\", null).Says();"),
        ("a plain class's constructor ending in params", "return new Line(\"l\").Says() + \"/\" + new Line(\"l\", 5, 1, 2).Says();"),
        ("a record's constructor ending in params", "return new Row(\"r\").Says() + \"/\" + new Row(\"r\", 5, 1, 2).Says();"),
        ("a factory as the surface writes it, called without the params list, with it, and with a key (#2744)",
            "return AppUI.Tally(\"t\").Says() + \"/\" + AppUI.Tally(\"t\", 3, [4, 5]).Says() + \"/\" + AppUI.Tally(\"t\", key: \"k\").Key;"),
        ("a factory over a params span, called without it, with it, and beside the constructor called without it (#2744)",
            "return AppUI.Marks(\"s\").Says() + \"/\" + AppUI.Marks(\"s\", [4, 5]).Says() + \"/\" + new Marks(\"s\").Says();"),
        ("a factory over a params span of characters, which is a text (#2744)",
            "return AppUI.Letters(\"s\").Says() + \"/\" + AppUI.Letters(\"s\", \"ab\").Says() + \"/\" + new Letters(\"s\", 'a').Says();"),
        ("a factory whose defaults are flags with no member of their own, a text to escape and an infinity (#2744)",
            "return AppUI.Tile().Says() + \"/\" + new Tile().Says();"),
        ("a component that declares no constructor and no member keeps what its initializer assigns (#3275)",
            "var held = new GlobalKey(\"g\"); var rule = new Rule { Key = \"k\", GlobalKey = held, Bookmark = \"b\", GridSpan = 2 }; "
            + "return rule.Key + rule.Bookmark + rule.GridSpan + (rule.GlobalKey == held) + (new Rule().Key == null);"),
        ("and what its factory hands it (#3275)", "return AppUI.Rule(\"k\").Key + (AppUI.Rule().Key == null);"),
        ("one with fields alone keeps the one its initializer assigns (#3275)",
            "return new Knob { Key = \"k\", Level = 3 }.Says() + \"/\" + new Knob().Says();"),
        ("one over a base of the app's that declares nothing either, abstract or not (#3275)",
            "var panel = new Panel { Key = \"k\", Bookmark = \"b\" }; var side = new Side { Key = \"s\", GridSpan = 2 }; "
            + "return panel.Key + panel.Bookmark + side.Key + side.GridSpan + (new Side().Key == null);"),
        ("a method ending in params", "return Sums.Of(\"m\") + \"/\" + Sums.Of(\"m\", 5, 1, 2);"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AComponentsConstructorParameters_AreWhatCSharpPasses(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
