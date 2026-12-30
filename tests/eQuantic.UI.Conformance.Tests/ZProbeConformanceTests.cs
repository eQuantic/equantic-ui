using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>Measures, one row each: a failure says what each side answers. Not part of any change.</summary>
public class ZProbeConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Collections.Immutable;
        using System.Linq;
        using System.Text.Json.Nodes;
        using eQuantic.UI.Primitives;

        public class Loops
        {
            public int Count;
            public event Action? Rang;
            public void Ring() => Rang?.Invoke();
            public void OverALoop() { var by = 2; for (var i = 0; i < 2; i++) { void Hear() => Count += by; if (i == 0) Rang += Hear; else Rang -= Hear; } }
            public void LambdaOverALoop() { var by = 2; foreach (var on in new[] { true, false }) { Action hear = () => Count += by; if (on) Rang += hear; else Rang -= hear; } }
            public void OverItsOwn() { for (var i = 0; i < 2; i++) { var by = i; void Hear() => Count += by + 1; if (i == 0) Rang += Hear; else Rang -= Hear; } }
            public bool FromAFunction() { var by = 2; Action Make() => () => Count += by; return Make() == Make(); }
        }

        public class Words : ICollection<string>
        {
            private readonly List<string> _items = new() { "a", "b" };
            public int Asked;
            public int Count { get { Asked++; return _items.Count; } }
            public bool IsReadOnly => false;
            public void Add(string item) => _items.Add(item);
            public void Clear() => _items.Clear();
            public bool Contains(string item) => _items.Contains(item);
            public void CopyTo(string[] array, int at) => _items.CopyTo(array, at);
            public bool Remove(string item) => _items.Remove(item);
            public IEnumerator<string> GetEnumerator() => _items.GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        """;

    [Theory]
    [InlineData("loop", "var l = new Loops(); l.OverALoop(); l.Ring(); Console.WriteLine(l.Count);")]
    [InlineData("loop lambda", "var l = new Loops(); l.LambdaOverALoop(); l.Ring(); Console.WriteLine(l.Count);")]
    [InlineData("loop own", "var l = new Loops(); l.OverItsOwn(); l.Ring(); Console.WriteLine(l.Count);")]
    [InlineData("from a function", "Console.WriteLine(new Loops().FromAFunction());")]
    [InlineData("objects of words", "var w = new Words(); var all = new List<object>(w); Console.WriteLine(all.Count + \" \" + w.Asked);")]
    [InlineData("list of objects of words", "var w = new Words(); IEnumerable<object> o = w; var all = o.ToList(); Console.WriteLine(all.Count + \" \" + w.Asked);")]
    [InlineData("array text", "var a = new JsonArray(1, \"b\"); Console.WriteLine(a.ToString());")]
    [InlineData("array json text", "var a = new JsonArray(1, \"b\"); Console.WriteLine(a.ToJsonString());")]
    [InlineData("object text", "var a = new JsonObject { [\"x\"] = 1 }; Console.WriteLine(a.ToString());")]
    [InlineData("array in a text", "var a = new JsonArray(1, \"b\"); Console.WriteLine($\"{a}\");")]
    [InlineData("node held", "JsonNode n = 1.5; object o = n; Console.WriteLine(o.ToString());")]
    [InlineData("true held", "JsonNode n = true; object o = n; Console.WriteLine(o + \"\");")]
    [InlineData("true text", "JsonNode n = true; Console.WriteLine(n + \"\");")]
    [InlineData("cast of an array", "var a = new JsonArray(1, 2); try { Console.WriteLine(string.Join(\",\", a.Cast<int>())); } catch (InvalidCastException) { Console.WriteLine(\"threw\"); }")]
    [InlineData("default array member", "var a = new (string?, int)[1]; Console.WriteLine(a[0].ToString());")]
    public void Measures(string name, string statements) =>
        ModuleGraph.AssertPrintsSameAsDotNet(Source, true, (name.Replace(' ', '_'), statements));
}
