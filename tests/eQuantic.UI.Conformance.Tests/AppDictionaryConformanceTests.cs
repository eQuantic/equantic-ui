using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A dictionary read through <c>IReadOnlyDictionary&lt;K, V&gt;</c> or <c>IDictionary&lt;K, V&gt;</c> answers by what it is: a class of the
/// app's by its own members, each asked as .NET asks it, and .NET's by the runtime's class. An app's was asked for the members of
/// JavaScript's <c>Map</c>, and threw at every one but its loop (#3288).
/// </summary>
public class AppDictionaryConformanceTests
{
    /// <summary>The app's own, which says what it was asked, and answers a <c>Count</c> and a miss no dictionary of .NET's answers.</summary>
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Diagnostics.CodeAnalysis;
        using System.Linq;

        public sealed record Row(int Id);
        public struct Spot { public int X; public int Y; }

        public class Prices : IReadOnlyDictionary<string, int>
        {
            public string Asked = "";
            private readonly List<string> _names = new() { "a", "b" };
            public int this[string key] { get { Asked += "item " + key + ";"; return key == "a" ? 7 : key == "b" ? 8 : throw new KeyNotFoundException("no " + key); } }
            public int Count { get { Asked += "count;"; return 42; } }
            public IEnumerable<string> Keys { get { Asked += "keys;"; return _names; } }
            public IEnumerable<int> Values { get { Asked += "values;"; return new[] { 7, 8 }; } }
            public bool ContainsKey(string key) { Asked += "has " + key + ";"; return _names.Contains(key); }
            public bool TryGetValue(string key, out int value) { Asked += "try " + key + ";"; value = key == "a" ? 7 : key == "b" ? 8 : -1; return value > 0; }
            public IEnumerator<KeyValuePair<string, int>> GetEnumerator() { yield return new("a", 7); yield return new("b", 8); }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public sealed class Stock : IDictionary<string, int>
        {
            public string Asked = "";
            private readonly Dictionary<string, int> _held = new();
            public int this[string key] { get { Asked += "get " + key + ";"; return _held[key]; } set { Asked += "set " + key + ";"; _held[key] = value; } }
            public ICollection<string> Keys => _held.Keys;
            public ICollection<int> Values => _held.Values;
            public int Count => _held.Count;
            public bool IsReadOnly => false;
            public void Add(string key, int value) { Asked += "add " + key + ";"; _held.Add(key, value); }
            public bool ContainsKey(string key) { Asked += "has " + key + ";"; return _held.ContainsKey(key); }
            public bool Remove(string key) { Asked += "remove " + key + ";"; return _held.Remove(key); }
            public bool TryGetValue(string key, out int value) { Asked += "try " + key + ";"; return _held.TryGetValue(key, out value); }
            public void Clear() { Asked += "clear;"; _held.Clear(); }
            void ICollection<KeyValuePair<string, int>>.Add(KeyValuePair<string, int> item) { Asked += "pair;"; Add(item.Key, item.Value); }
            bool ICollection<KeyValuePair<string, int>>.Contains(KeyValuePair<string, int> item) => _held.ContainsKey(item.Key);
            void ICollection<KeyValuePair<string, int>>.CopyTo(KeyValuePair<string, int>[] array, int at) { }
            bool ICollection<KeyValuePair<string, int>>.Remove(KeyValuePair<string, int> item) { Asked += "out;"; return Remove(item.Key); }
            public IEnumerator<KeyValuePair<string, int>> GetEnumerator() { foreach (var entry in _held) yield return entry; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        /// <summary>One that is both, whose pairs' members are written as its own.</summary>
        public sealed class Both : IDictionary<string, int>, IReadOnlyDictionary<string, int>
        {
            public string Asked = "";
            private readonly SortedDictionary<string, int> _held = new();
            public int this[string key] { get => _held[key]; set => _held[key] = value; }
            public ICollection<string> Keys => _held.Keys;
            public ICollection<int> Values => _held.Values;
            IEnumerable<string> IReadOnlyDictionary<string, int>.Keys => Keys;
            IEnumerable<int> IReadOnlyDictionary<string, int>.Values => Values;
            public int Count => _held.Count;
            public bool IsReadOnly => false;
            public void Add(string key, int value) { Asked += "key;"; _held.Add(key, value); }
            public void Add(KeyValuePair<string, int> item) { Asked += "pair;"; _held.Add(item.Key, item.Value); }
            public bool Contains(KeyValuePair<string, int> item) => _held.ContainsKey(item.Key);
            public bool ContainsKey(string key) => _held.ContainsKey(key);
            public bool Remove(string key) { Asked += "out key;"; return _held.Remove(key); }
            public bool Remove(KeyValuePair<string, int> item) { Asked += "out pair;"; return _held.Remove(item.Key); }
            public bool TryGetValue(string key, out int value) => _held.TryGetValue(key, out value);
            public void Clear() => _held.Clear();
            public void CopyTo(KeyValuePair<string, int>[] array, int at) { }
            public IEnumerator<KeyValuePair<string, int>> GetEnumerator() { foreach (var entry in _held) yield return entry; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        /// <summary>One whose spot is filled a member at a time, and whose keys are no text.</summary>
        public sealed class Spots : IReadOnlyDictionary<Row, Spot>
        {
            private static readonly Row Only = new(1);
            public Spot this[Row key] => new() { X = key.Id, Y = 1 };
            public int Count => 1;
            public IEnumerable<Row> Keys => new[] { Only };
            public IEnumerable<Spot> Values => new[] { new Spot { X = 1 } };
            public bool ContainsKey(Row key) => key == Only;
            public bool TryGetValue(Row key, out Spot value) { value.X = key.Id; value.Y = 2; return key == Only; }
            public IEnumerator<KeyValuePair<Row, Spot>> GetEnumerator() { yield return new(Only, this[Only]); }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public interface IPrices : IReadOnlyDictionary<string, int> { }
        public sealed class Listed : Prices, IPrices { }

        public static class Of
        {
            public static int Sum<T>(T prices, string key) where T : IReadOnlyDictionary<string, int> => prices[key] + prices.Count + (prices.TryGetValue(key, out var n) ? n : 0);
        }
        """;

    /// <summary>The reads of both interfaces, over what each may hold.</summary>
    private const string Reads = """
        var read = "";
        read += m["a"] + "|" + m.ContainsKey("a") + "|" + m.ContainsKey("z") + "|" + m.Count + "|" + string.Join(",", m.Keys) + "|" + string.Join(",", m.Values);
        read += "|" + m.TryGetValue("a", out var found) + found + "|" + m.TryGetValue("z", out var missed) + missed + "|" + m.TryGetValue("b", out _);
        read += "|" + m.Keys.Contains("b") + "|" + m.Keys.Count() + "|" + m.Values.Sum() + "|" + m.Any(entry => entry.Value == 8);
        foreach (var (key, value) in m) read += "|" + key + value;
        try { read += m["z"]; } catch (KeyNotFoundException e) { read += "|" + e.Message; }
        read += "|" + (m is { Count: > 1 }) + "|" + (none is null) + (none?.Count).GetValueOrDefault() + (none?.ContainsKey("a") ?? false) + "|" + maybe?["a"] + "|" + maybe?.Count;
        """;

    private static string Read(string face, string value, string after = "return read;") =>
        $"{face}<string, int> m = {value}; {face}<string, int>? none = null; {face}<string, int>? maybe = {value}; {Reads} {after}";

    [SkippableFact]
    public void AReadOnlyDictionary_AnswersByWhatItIs() => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("AppsOwn", Read("IReadOnlyDictionary", "new Prices()", "return read + ((Prices)m).Asked;")),
        ("AppsThatIsBoth", "var stock = new Stock(); stock[\"a\"] = 7; stock[\"b\"] = 8; IDictionary<string, int> m = stock; IDictionary<string, int>? none = null; IDictionary<string, int>? maybe = stock; " + Reads + " return read + stock.Asked;"),
        ("Dictionary", Read("IReadOnlyDictionary", "new Dictionary<string, int> { [\"a\"] = 7, [\"b\"] = 8 }")),
        ("Sorted", Read("IReadOnlyDictionary", "new SortedDictionary<string, int> { [\"b\"] = 8, [\"a\"] = 7 }")),
        ("SortedList", Read("IDictionary", "new SortedList<string, int> { [\"b\"] = 8, [\"a\"] = 7 }")),
        ("DictionaryWritten", Read("IDictionary", "new Dictionary<string, int> { [\"a\"] = 7, [\"b\"] = 8 }")));

    [SkippableFact]
    public void ALookupWithADefault_AsksTryGetValue() => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("AppsOwn", "var p = new Prices(); IReadOnlyDictionary<string, int> m = p; return m.GetValueOrDefault(\"a\") + \"|\" + m.GetValueOrDefault(\"z\") + \"|\" + m.GetValueOrDefault(\"z\", 5) + \"|\" + CollectionExtensions.GetValueOrDefault(m, \"b\") + \"|\" + p.Asked;"),
        ("Dictionary", "IReadOnlyDictionary<string, int> m = new Dictionary<string, int> { [\"a\"] = 7 }; return m.GetValueOrDefault(\"a\") + \"|\" + m.GetValueOrDefault(\"z\") + \"|\" + m.GetValueOrDefault(\"z\", 5);"),
        ("ADefaultWithAnEffect", "var n = 0; IReadOnlyDictionary<string, int> m = new Prices(); return m.GetValueOrDefault(\"a\", ++n) + \"|\" + m.GetValueOrDefault(\"z\", ++n) + \"|\" + n;"));

    /// <summary>What <c>IDictionary</c> writes, each through the member C# calls.</summary>
    [SkippableTheory]
    [InlineData("new Stock()", "((Stock)m).Asked")]
    [InlineData("new Dictionary<string, int>()", "\"\"")]
    [InlineData("new SortedDictionary<string, int>()", "\"\"")]
    public void AWrite_GoesToWhatItIs(string made, string asked) => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("Writes", $$"""
            IDictionary<string, int> m = {{made}};
            var said = "";
            m["a"] = 1; m["a"] += 2; m["a"]++; m.Add("b", 5);
            said += (m["c"] = 9) + "|" + m.TryAdd("c", 1) + "|" + m.TryAdd("d", 4) + "|" + m.Remove("b") + "|" + m.Remove("b");
            said += "|" + m.Remove("c", out var gone) + gone + "|" + m.Remove("c", out var none) + none;
            try { m.Add("a", 1); } catch (ArgumentException) { said += "|again"; }
            said += "|" + string.Join(",", m.Select(entry => entry.Key + entry.Value).OrderBy(text => text)) + "|" + m.Count;
            m.Clear();
            return said + "|" + m.Count + "|" + {{asked}};
            """),
        ("ANullKey", $"IDictionary<string, int> m = {made}; try {{ return m[null!] + \"\"; }} catch (ArgumentNullException) {{ return \"null\"; }}"));

    /// <summary>The two that take a pair, which <c>IDictionary</c> has beside the ones that take a key.</summary>
    [SkippableTheory]
    [InlineData("new Stock()", "((Stock)m).Asked")]
    [InlineData("new Both()", "((Both)m).Asked")]
    [InlineData("new Dictionary<string, int>()", "\"\"")]
    public void APair_IsAddedAndRemoved_ByWhatItIs(string made, string asked) => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("ThroughTheDictionary", $$"""
            IDictionary<string, int> m = {{made}};
            m.Add(new KeyValuePair<string, int>("a", 1)); m.Add("b", 2);
            return m.Remove(new KeyValuePair<string, int>("a", 1)) + "|" + m.Remove("b") + "|" + m.Remove("b") + "|" + m.Count + "|" + {{asked}};
            """),
        ("ThroughTheCollection", $$"""
            IDictionary<string, int> m = {{made}}; ICollection<KeyValuePair<string, int>> pairs = m;
            pairs.Add(new("a", 1)); pairs.Add(new("b", 2));
            return pairs.Remove(new("a", 1)) + "|" + pairs.Count + "|" + m.ContainsKey("b") + "|" + {{asked}};
            """));

    /// <summary>A class that is both interfaces answers through each, and through itself.</summary>
    [SkippableFact]
    public void AClassThatIsBoth_AnswersThroughEach() => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("Each", "var both = new Both { { \"a\", 1 } }; both.Add(new KeyValuePair<string, int>(\"b\", 2)); IReadOnlyDictionary<string, int> read = both; IDictionary<string, int> written = both; written[\"c\"] = 3; return read[\"b\"] + \"|\" + read.Count + \"|\" + written.Count + \"|\" + string.Join(\",\", read.Keys) + \"|\" + string.Join(\",\", written.Values) + \"|\" + both.Remove(\"a\") + both.Remove(new KeyValuePair<string, int>(\"b\", 2)) + \"|\" + read.Count + \"|\" + both.Asked;"));

    /// <summary>.NET's extensions over the two interfaces, called on the app's class itself.</summary>
    [SkippableFact]
    public void AnExtension_OverTheAppsClass_AsksIt() => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("Prices", "var p = new Prices(); return p.GetValueOrDefault(\"a\") + \"|\" + p.GetValueOrDefault(\"z\", 3) + \"|\" + p.Asked;"),
        ("Stock", "var s = new Stock(); return s.TryAdd(\"a\", 1) + \"|\" + s.TryAdd(\"a\", 2) + \"|\" + s.Remove(\"a\", out var gone) + gone + \"|\" + s.Remove(\"a\", out var none) + none + \"|\" + s.Asked;"));

    /// <summary>The variable is handed as C# hands it: a field, an element and a struct the body fills a member at a time.</summary>
    [SkippableFact]
    public void TheVariable_IsWrittenWhereItStands() => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("Element", "IReadOnlyDictionary<string, int> m = new Prices(); var at = 0; var held = new int[2]; m.TryGetValue(\"a\", out held[at++]); m.TryGetValue(\"z\", out held[at++]); return held[0] + \"|\" + held[1] + \"|\" + at;"),
        ("Struct", "IReadOnlyDictionary<Row, Spot> m = new Spots(); m.TryGetValue(new Row(3), out var spot); var one = m[new Row(1)]; one.X = 9; return spot.X + \"|\" + spot.Y + \"|\" + one.X + \"|\" + m[new Row(1)].X + \"|\" + m.ContainsKey(new Row(1)) + \"|\" + m.Keys.Contains(new Row(1));"),
        ("RecordKey", "IReadOnlyDictionary<Row, int> m = new Dictionary<Row, int> { [new Row(1)] = 5 }; return m[new Row(1)] + \"|\" + m.Keys.Contains(new Row(1)) + \"|\" + m.Keys.Contains(new Row(2)) + \"|\" + m.TryGetValue(new Row(1), out var n) + n;"),
        ("Reference", "IReadOnlyDictionary<string, string> m = new Dictionary<string, string>(); return m.TryGetValue(\"a\", out var text) + \"|\" + (text is null) + \"|\" + (m.GetValueOrDefault(\"a\") ?? \"none\");"));

    /// <summary>An interface of the app's that is one, and a type parameter held to one.</summary>
    [SkippableFact]
    public void AnInterfaceOfTheApps_AndATypeParameter_AreAsked() => ModuleGraph.AssertSameAsDotNet(Types, false,
        ("OfTheApps", "IPrices m = new Listed(); return m[\"a\"] + \"|\" + m.Count + \"|\" + m.ContainsKey(\"b\") + \"|\" + m.TryGetValue(\"z\", out var n) + n + \"|\" + string.Join(\",\", m.Keys) + \"|\" + m.GetValueOrDefault(\"b\");"),
        ("ParameterOverTheApps", "return Of.Sum(new Prices(), \"a\");"),
        ("ParameterOverDotNets", "return Of.Sum(new Dictionary<string, int> { [\"a\"] = 7 }, \"a\");"));
}
