using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An object of a generic type that says no text of its own writes the name of its type with the arguments it was made of, as
/// Object.ToString does (#3313): <c>My.App.Box`1[System.Int32]</c>, where the browser wrote <c>[object Object]</c>, and a record's
/// text for a struct. One twin stands for every closing of a generic type, so the name is written where the arguments are known.
/// </summary>
public class GenericObjectTextConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        namespace My.App
        {
            public enum Tone { Warm, Cool }
            public class Box<T> { public T? Value; }
            public class Two<T, U> { public T? A; public U? B; }
            public struct Slot<T> { public T Value; }
            public class Outer<T> { public class In { } public struct Cell<U> { public U V; } public class Said { public override string ToString() => "said"; } }
            public class IntBox : Box<int> { }
            public class Over<T> : Box<T> { }
            public class Told : Box<int> { public override string ToString() => "told"; }
            public class Titled<T> { public override string ToString() => "titled"; }
            public class OverTitled<T> : Titled<T> { }
            public class Changed<T> : EventArgs { public T? To; }
            public interface IShape { }
            public abstract class Shape { }
            public class Round<T> : Shape, IShape { }
            public class Plain { }
            public class OverPlain<T> : Plain { }
            public abstract class Tree<T> { }
            public class Leaf<T> : Tree<T> { }
            public record Row(Box<int> B, Slot<string> S);
            public record Kept<T>(T V);
            public class Page<T> : IReadOnlyList<T>
            {
                private readonly List<T> _items = new();
                public Page(params T[] items) { _items.AddRange(items); }
                public T this[int at] => _items[at];
                public int Count => _items.Count;
                public IEnumerator<T> GetEnumerator() { foreach (var item in _items) yield return item; }
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }
            public static class Make
            {
                public static Box<T> Of<T>(T value) => new Box<T> { Value = value };
                public static string Show(object? value) => $"<{value}>" + value + value?.ToString();
                public static string Drawn(IShape shape) => shape.ToString() + $"{shape}";
                public static string Based(Shape shape) => shape + "|" + shape.ToString();
            }
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a class", "var b = new My.App.Box<int> { Value = 1 }; return b + \"|\" + $\"{b}\" + \"|\" + b.ToString();"),
        ("a struct", "var s = new My.App.Slot<int> { Value = 1 }; return s + \"|\" + $\"{s}\" + \"|\" + s.ToString();"),
        ("one nested in a generic type", "return new My.App.Outer<int>.In() + \"|\" + new My.App.Outer<int>.In().ToString() + \"|\" + new My.App.Outer<int>.Cell<string>().ToString() + \"|\" + new My.App.Outer<int>.Said();"),
        ("two arguments", "return new My.App.Two<int, string>().ToString() + new My.App.Two<My.App.Tone, My.App.Plain>();"),
        ("an argument that is a type of its own shape",
            "return new My.App.Box<int[]>() + \"|\" + new My.App.Box<List<int>>() + \"|\" + new My.App.Box<int?>() + \"|\" + new My.App.Box<(int, string)>() + \"|\" + new My.App.Box<My.App.Box<bool>>() + \"|\" + new My.App.Box<dynamic>() + \"|\" + new My.App.Box<Dictionary<string, decimal>>();"),
        ("a null one", "My.App.Box<int>? b = null; return b + \"|\" + $\"{b}\" + \"|\" + b?.ToString();"),
        ("a null one asked for its text", "My.App.Box<int>? b = null; return b!.ToString();"),
        ("a nullable struct", "My.App.Slot<int>? s = null; My.App.Slot<int>? t = new My.App.Slot<int>(); return s + \"|\" + s.ToString() + \"|\" + t + \"|\" + $\"{t}\" + \"|\" + t.ToString();"),
        ("one derived from it that is not generic", "My.App.Box<int> b = new My.App.IntBox(); return b + \"|\" + b.ToString() + \"|\" + new My.App.IntBox();"),
        ("a generic one derived from it", "My.App.Box<int> b = new My.App.Over<int>(); return b + \"|\" + b.ToString() + \"|\" + new My.App.Over<string>();"),
        ("one derived from it that says its text", "My.App.Box<int> b = new My.App.Told(); return b + \"|\" + b.ToString() + \"|\" + $\"{b}\";"),
        ("a text of its own, and one that takes it", "return new My.App.Titled<int>() + \"|\" + new My.App.OverTitled<int>().ToString();"),
        ("an EventArgs of the app's", "return new My.App.Changed<int>().ToString();"),
        ("held as an object", "object o = new My.App.Box<int>(); return My.App.Make.Show(o) + My.App.Make.Show(new My.App.Two<int, bool>()) + My.App.Make.Show(new My.App.Slot<long>());"),
        ("held as an interface", "My.App.IShape s = new My.App.Round<int>(); return s + \"|\" + My.App.Make.Drawn(s) + My.App.Make.Drawn(new My.App.Round<string>());"),
        ("held as a base", "My.App.Shape s = new My.App.Round<int>(); My.App.Plain p = new My.App.OverPlain<int>(); return My.App.Make.Based(s) + \"|\" + p + \"|\" + p.ToString() + \"|\" + new My.App.Plain();"),
        ("held as an abstract generic base", "My.App.Tree<int> t = new My.App.Leaf<int>(); return t + \"|\" + $\"{t}\" + \"|\" + t.ToString();"),
        ("held as dynamic", "dynamic d = new My.App.Box<int>(); return \"\" + (object)d;"),
        ("made by generic code", "var b = My.App.Make.Of(\"a\"); object o = My.App.Make.Of(1m); return b + \"|\" + o + \"|\" + My.App.Make.Show(b);"),
        ("cast, tested and taken back", "var b = new My.App.Over<int>(); var o = (object)b; var i = b as object; var back = (My.App.Box<int>)o; return o + \"|\" + i + \"|\" + back + \"|\" + (o is My.App.Over<int> again ? again + \"\" : \"no\");"),
        ("a struct boxed is a copy", "var s = new My.App.Slot<int> { Value = 1 }; object o = s; s.Value = 2; return o + \"|\" + ((My.App.Slot<int>)o).Value + \"|\" + s.Value + \"|\" + s;"),
        ("a member of a record", "return new My.App.Row(new My.App.Box<int>(), new My.App.Slot<string>()).ToString();"),
        ("an item of a tuple, a pair and an anonymous object",
            "return (new My.App.Box<int>(), 1).ToString() + new KeyValuePair<string, My.App.Box<int>>(\"k\", new My.App.Box<int>()) + new { B = new My.App.Box<int>(), S = new My.App.Slot<int>() };"),
        ("through .NET's formats", "var b = new My.App.Box<int>(); return string.Format(\"{0}|{1,30}|{0:N2}\", b, b) + string.Concat(b, \"|\", b) + $\"{b,30}|{b:X}\";"),
        ("joined", "var all = new[] { new My.App.Box<int>(), new My.App.Over<int>() }; return string.Join(\", \", all) + string.Join(\"; \", new object[] { all[0], 1 }) + string.Concat(all.AsEnumerable());"),
        ("walked as objects", "var all = new List<My.App.Box<int>> { new() }; var text = \"\"; foreach (object o in all) text += o; return text + string.Join(\",\", all.Cast<object>()) + string.Join(\",\", all.Select(b => (object)b));"),
        ("put in a list of objects", "var all = new List<object>(); all.Add(new My.App.Box<int>()); all.Add(new My.App.Slot<int>()); return all[0] + \"|\" + all[1] + \"|\" + string.Join(\",\", all);"),
        ("its text handed on", "var b = new My.App.Box<int>(); var s = new My.App.Slot<int>(); Func<string?> f = b.ToString; Func<string?> g = s.ToString; return f() + \"|\" + g();"),
        ("a list of the app's own", "var p = new My.App.Page<int>(1, 2); IEnumerable<int> e = p; object o = p; return p + \"|\" + e + \"|\" + o + \"|\" + p.Sum() + \"|\" + new List<int>(p).Count;"),
        ("a list of the app's own, of what a box carries",
            "var p = new My.App.Page<char>('a'); object o = p; System.Collections.IEnumerable e = p; return o + \"|\" + e + \"|\" + string.Concat(e.Cast<char>());"),
        ("chosen between two", "var yes = DateTime.Now.Year > 2000; object o = yes ? new My.App.Box<int>() : \"none\"; object? n = null; return o + \"|\" + (n ?? new My.App.Box<bool>());"),
        ("a builder's", "var text = new System.Text.StringBuilder(); text.Append(new My.App.Box<int>()).Append('|').AppendFormat(\"{0}\", new My.App.Slot<int>()); return text.ToString();"),
        ("equality is asked of the object still", "var b = new My.App.Box<int>(); object o = b; return (o == (object)b) + \"|\" + b.Equals(o) + \"|\" + o.Equals(new My.App.Box<int>()) + \"|\" + new My.App.Slot<int> { Value = 1 }.Equals(new My.App.Slot<int> { Value = 1 });"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnObjectOfAGenericType_WritesItsTypeAndItsArguments(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
