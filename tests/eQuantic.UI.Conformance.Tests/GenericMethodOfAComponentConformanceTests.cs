using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A generic method written in a component runs as .NET runs it, in the SDK's TypeScript and in plain JavaScript
/// (#2661). The component's writer kept the method's type parameters in both, and <c>static copy&lt;T&gt;(items)</c>
/// is a syntax error in the second, so the whole module failed to load. A type parameter is also no type of the app:
/// one that has the name of an app's class does not bring the class in, and a method beside it that means the class
/// still does.
/// </summary>
public class GenericMethodOfAComponentConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;

        public class Item { public static int Read = 0; public string Name = "item"; public Item() { Read++; } }

        public sealed class Names : StatelessComponent
        {
            public static List<T> Copy<T>(List<T> items) { List<T> next = [.. items]; return next; }
            public static T[] Pair<T>(T left, T right) { T[] both = [left, right]; return both; }
            public static string Tell<T>(T value) { (T Kept, int Count) held = (value, 1); T again = held.Kept; return again + ":" + held.Count; }
            public static string NameOf<T>(T value) where T : Item => value.Name;
            public static TOut Map<TIn, TOut>(TIn value, Func<TIn, TOut> map) { Func<TIn, TOut> held = map; return held(value); }
            public static int Many<Item>(Item one) { List<Item> all = [one, one]; Item last = all[1]; return last == null ? 0 : all.Count; }
            public static string Made() { Item one = new(); return one.Name; }
            public T First<T>(List<T> items) { T head = items[0]; return head; }
            public static int Inside(int n) { T Same<T>(T value) { T kept = value; return kept; } return Same(n) + Same("ab").Length; }
            public override VisualNode Build(ComponentContext context) => new Text(Copy(["a"])[0], TypeRole.BodyM);
        }

        public sealed class Counter : StatefulComponent
        {
            private List<string> _seen = ["x"];
            public T Last<T>(List<T> items) { T tail = items[^1]; _seen.Add("y"); return tail; }
            public int Seen => _seen.Count;
            public override VisualNode Build(ComponentContext context) => new Text(Last(_seen), TypeRole.BodyM);
        }

        public sealed class Listing<T> : StatelessComponent
        {
            public List<T> Rows { get; init; } = [];
            public T? Chosen { get; init; }
            public List<U> Each<U>(Func<T, U> read) { List<U> all = []; foreach (T row in Rows) { U one = read(row); all.Add(one); } return all; }
            public override VisualNode Build(ComponentContext context) => new Text("" + Chosen, TypeRole.BodyM);
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGenericMethodOfAComponent_RunsAsInDotNet(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a list copied", """var from = new List<string> { "a", "b" }; var to = Names.Copy(from); to.Add("c"); return from.Count + ":" + to[1] + to.Count;"""),
            ("the type argument written", "return Names.Copy<int>([4, 5])[1];"),
            ("an array of the parameter", "return string.Join(',', Names.Pair(1, 2));"),
            ("a tuple of the parameter", """return Names.Tell("v");"""),
            ("a parameter held to a class", "return Names.NameOf(new Item());"),
            ("two parameters", "return Names.Map(20, n => n + 0.5);"),
            ("a parameter named as a class of the app", """return Names.Many("x");"""),
            ("that class of the app, in a method beside it", "return Names.Made();"),
            ("a method of an instance", "return new Names().First(new List<int> { 7, 8 });"),
            ("a local function", "return Names.Inside(3);"),
            ("a stateful component's", """var counter = new Counter(); return counter.Last(new List<int> { 1, 9 }) + ":" + counter.Seen;"""),
            ("a generic component's own", """var rows = new Listing<int> { Rows = [1, 2], Chosen = 2 }; return string.Join(',', rows.Each(n => "r" + n)) + rows.Chosen;"""));
}
