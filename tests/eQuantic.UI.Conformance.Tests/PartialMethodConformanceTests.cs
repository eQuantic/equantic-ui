using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The two halves of a partial method are one method, whichever is written first, in every kind of type a page's module
/// graph holds (#2969). A component's was read as two methods of one name with its defining half first, so the one with
/// the body was left out, and the page called a method its twin did not have. One nobody implements is no method, and C#
/// drops the call with its arguments.
/// </summary>
public class PartialMethodConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Web;

        public static class Seen { public static string Log = ""; public static int Note(string what) { Log += what; return 1; } }

        public sealed partial class Board : StatelessComponent
        {
            public static partial string Of(string label);
            public static partial string Of(string label) => "<" + label + ">";
            public partial string Own(int n);
            public partial string Own(int n) { return "own" + n; }
            public static partial int Block(int n) { return n * 2; }
            public static partial int Block(int n);
            public partial List<TItem> Twice<TItem>(TItem one);
            public partial List<TItem> Twice<TItem>(TItem one) { List<TItem> all = [one, one]; return all; }
            partial void OnChanged(int n);
            public string Changed() { OnChanged(Seen.Note("argument")); return Seen.Log; }
            partial void OnSaved(int n);
            partial void OnSaved(int n) => Seen.Note("saved" + n);
            public string Saved() { OnSaved(3); return Seen.Log; }
            partial void OnMoved(int n);
            private void OnMoved(string to) => Seen.Note("moved " + to);
            public string Moved() { OnMoved(Seen.Note("argument")); OnMoved("up"); return Seen.Log; }
            public override partial VisualNode Build(ComponentContext context) => new Text(Of("a"), TypeRole.BodyM);
            public override partial VisualNode Build(ComponentContext context);
        }

        public sealed partial class Counter : StatefulComponent
        {
            private int _count = 4;
            public partial int Next(int by);
            public partial int Next(int by) { _count += by; return _count; }
            public override partial VisualNode Build(ComponentContext context);
            public override partial VisualNode Build(ComponentContext context) => new Text("" + _count, TypeRole.BodyM);
        }

        public sealed partial class Mark : HtmlElement
        {
            public static partial string Of(string label);
            public static partial string Of(string label) => "[" + label + "]";
            public partial string Own();
            public partial string Own() => Of("own");
            public override HtmlNode Render() => new() { Tag = "span" };
        }

        public partial class Plain
        {
            public int Kept = 2;
            public partial int Own(int n);
            public partial int Own(int n) => n + Kept;
            public static partial string Of(string label);
            public static partial string Of(string label) { return label + "!"; }
            partial void OnChanged(int n);
            public string Changed() { OnChanged(Seen.Note("argument")); return Seen.Log; }
            public string ChangedOf(Plain? other) { other?.OnChanged(Seen.Note("argument")); this.OnChanged(int.TryParse("4", out var n) ? n : 0); n = 7; return Seen.Log + n; }
            partial void OnMoved(int n);
            private void OnMoved(string to) => Seen.Note("moved " + to);
            public string Moved() { OnMoved(Seen.Note("argument")); OnMoved("up"); return Seen.Log; }
            private Plain Made() { Seen.Note("receiver"); return this; }
            public string ChangedOfMade() { Made().OnChanged(1); Made()?.OnChanged(2); return Seen.Log; }
            private void Arrow() => OnChanged(Seen.Note("argument"));
            public string Lambda() { Action change = () => OnChanged(Seen.Note("argument")); change(); Arrow(); return Seen.Log; }
        }

        public partial class Built
        {
            public int Kept;
            public partial Built(int kept);
            public partial Built(int kept) { Kept = kept * 2; }
        }

        public partial struct Pair
        {
            public int Left, Right;
            public partial Pair(int left, int right) { Left = left; Right = right; }
            public partial Pair(int left, int right);
        }

        public sealed partial class Named : StatelessComponent
        {
            public string Kept { get; }
            public partial Named(string name);
            public partial Named(string name) { Kept = name + "."; }
            public override VisualNode Build(ComponentContext context) => new Text(Kept, TypeRole.BodyM);
        }

        public sealed partial record Row(int N)
        {
            public partial int Own(int n);
            public partial int Own(int n) => n * N;
            public static partial Row Of(int n);
            public static partial Row Of(int n) { return new Row(n); }
            partial void OnMoved(int n);
            private void OnMoved(string to) => Seen.Note("moved " + to);
            public string Moved() { OnMoved(Seen.Note("argument")); OnMoved("up"); return Seen.Log; }
        }

        public partial struct Cell
        {
            public int Value;
            public partial void Add(int n);
            public partial void Add(int n) { Value += n; }
            public static partial int Of(in Cell cell);
            public static partial int Of(in Cell cell) => cell.Value;
        }

        public static partial class Texts
        {
            public static partial string Joined(this IEnumerable<string> texts, string by);
            public static partial string Joined(this IEnumerable<string> texts, string by) => string.Join(by, texts);
            public static partial int Count(int n) { return n < 1 ? 0 : 1 + Count(n - 1); }
            public static partial int Count(int n);
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void APartialMethod_RunsAsInDotNet(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a component's static one", """return Board.Of("a");"""),
            ("a component's own", "return new Board().Own(3);"),
            ("the implementing half first", "return Board.Block(4);"),
            ("a generic one", """return string.Join(',', new Board().Twice("x"));"""),
            ("a component's nobody implements", """Seen.Log = ""; return new Board().Changed();"""),
            ("a component's private one", """Seen.Log = ""; return new Board().Saved();"""),
            ("a component's nobody implements, beside an overload", """Seen.Log = ""; return new Board().Moved();"""),
            ("a class's nobody implements, beside an overload", """Seen.Log = ""; return new Plain().Moved();"""),
            ("a record's nobody implements, beside an overload", """Seen.Log = ""; return new Row(1).Moved();"""),
            ("a stateful component's", "var counter = new Counter(); counter.Next(2); return counter.Next(3);"),
            ("an element's static one", """return Mark.Of("b");"""),
            ("an element's own", "return new Mark().Own();"),
            ("a class's own", "return new Plain().Own(5);"),
            ("a class's static one", """return Plain.Of("c");"""),
            ("a class's nobody implements", """Seen.Log = ""; return new Plain().Changed();"""),
            ("a class's nobody implements, through another", """Seen.Log = ""; return new Plain().ChangedOf(new Plain());"""),
            ("a class's nobody implements, of what a call answers", """Seen.Log = ""; return new Plain().ChangedOfMade();"""),
            ("a class's nobody implements, in a lambda and an arrow", """Seen.Log = ""; return new Plain().Lambda();"""),
            ("a class's constructor", "return new Built(4).Kept;"),
            ("a struct's constructor", "var pair = new Pair(1, 2); return pair.Left * 10 + pair.Right;"),
            ("a component's constructor", """return new Named("n").Kept;"""),
            ("a record's own", "return new Row(3).Own(4);"),
            ("a record's static one", "return Row.Of(6).N;"),
            ("a struct's own", "var cell = new Cell { Value = 1 }; cell.Add(4); return cell.Value;"),
            ("a struct's static one", "var cell = new Cell { Value = 7 }; return Cell.Of(in cell);"),
            ("a static class's extension", """return new[] { "a", "b" }.Joined("-");"""),
            ("a static class's that calls itself", "return Texts.Count(3);"));
}
