using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A dictionary's <c>Add</c>, a collection initializer and the constructor that copies pairs refuse a
/// key already there with .NET's words, where the indexer's write, an object initializer's
/// <c>[key] = value</c> and <c>TryAdd</c> replace or decline as they always did (#440, #395). And a
/// <c>KeyValuePair</c> built by the app is the pair a dictionary yields (#433).
/// </summary>
public class DictionaryAddConformanceTests
{
    [SkippableTheory]
    [InlineData("var d = new Dictionary<string, int>(); d.Add(\"a\", 1); try { d.Add(\"a\", 2); return \"added\"; } catch (Exception e) { return e.Message; }")] // "An item with the same key has already been added. Key: a"
    [InlineData("try { var d = new Dictionary<string, int> { { \"a\", 1 }, { \"a\", 2 } }; return \"built\"; } catch (Exception e) { return e.Message; }")]  // the same words
    [InlineData("var d = new Dictionary<string, int> { [\"a\"] = 1, [\"a\"] = 2 }; return d[\"a\"] + \",\" + d.Count;")]                                     // "2,1"
    [InlineData("var d = new Dictionary<string, int>(); d[\"a\"] = 1; d[\"a\"] = 2; return d[\"a\"] + \",\" + d.TryAdd(\"a\", 3) + \",\" + d[\"a\"];")]      // "2,False,2"
    [InlineData("var src = new List<KeyValuePair<string, int>> { new(\"a\", 1), new(\"a\", 2) }; try { var d = new Dictionary<string, int>(src); return \"built\"; } catch (Exception e) { return e.Message; }")] // the same words
    [InlineData("var d = new SortedDictionary<int, string>(); d.Add(2, \"b\"); try { d.Add(2, \"c\"); return \"added\"; } catch (Exception e) { return e.Message; }")] // "...Key: 2"
    [InlineData("var d = new SortedList<int, string>(); d.Add(2, \"b\"); try { d.Add(2, \"c\"); return \"added\"; } catch (Exception e) { return e.Message; }")]      // "...Key: 2 (Parameter 'key')"
    [InlineData("var d = new SortedList<int, string> { [1] = \"a\", [1] = \"b\" }; return d[1];")]                                                         // "b"
    [InlineData("var log = \"\"; Func<string, string> k = s => { log += s; return s; }; try { var d = new Dictionary<string, int> { { k(\"a\"), 1 }, { k(\"a\"), 2 }, { k(\"b\"), 3 } }; } catch (Exception) { } return log;")] // "aa": the third entry never runs
    [InlineData("var log = \"\"; Func<string?, string?> k = s => { log += s; return s; }; try { var d = new SortedDictionary<string, int> { [k(null)] = 1, [k(\"b\")] = 2 }; } catch (Exception) { } return log;")] // "": a null key stops the rest
    public void Add_RefusesAKeyAlreadyThere_TheIndexerReplaces(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    private const string Types = "public record Point(int X, int Y); public enum Hue { Red = 1, DeepBlue = 2 } [Flags] public enum Edges { None = 0, Left = 1, Top = 2 }";

    /// <summary>
    /// Every form that adds or reads by a key, over each kind of key: the refusals of <c>Add</c>, a collection initializer, the
    /// constructor that copies pairs, <c>ToDictionary</c> and an <c>Add</c> to what it built, and a read of a key that is not
    /// there, each in .NET's words, which write the key as its type does. Then the two that refuse nothing: an object
    /// initializer, whose last write wins, and <c>TryAdd</c>.
    /// </summary>
    [SkippableTheory]
    [InlineData("string", "\"a\"")]
    [InlineData("int", "1")]
    [InlineData("Point", "new Point(1, 2)")]
    [InlineData("(int, int)", "(1, 2)")]
    [InlineData("((int, bool), string)", "((1, true), \"x\")")]
    [InlineData("Hue", "Hue.DeepBlue")]
    [InlineData("Hue?", "(Hue?)Hue.DeepBlue")]
    [InlineData("Edges", "(Edges.Left | Edges.Top)")]
    [InlineData("(Hue, char)", "(Hue.DeepBlue, 'c')")]
    [InlineData("bool", "true")]
    [InlineData("long", "9007199254740993L")]
    [InlineData("float", "0.1f")]
    [InlineData("double", "1e21")]
    [InlineData("double", "-0.0")]
    [InlineData("decimal", "1.50m")]
    [InlineData("DateTime", "new DateTime(2026, 1, 2, 3, 4, 5)")]
    [InlineData("TimeSpan", "TimeSpan.FromMinutes(90)")]
    public void AKeyIsRefusedInItsTypesWords_ByEveryFormThatAdds(string type, string key)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var statements = $$"""
            Func<Action, string> say = act => { try { act(); return "nothing"; } catch (Exception e) { return e.Message; } };
            var d = new Dictionary<{{type}}, int>();
            d.Add({{key}}, 1);
            var said = say(() => d.Add({{key}}, 2));
            said += "|" + say(() => { var listed = new Dictionary<{{type}}, int> { { {{key}}, 1 }, { {{key}}, 2 } }; });
            said += "|" + say(() => { var copied = new Dictionary<{{type}}, int>(new List<KeyValuePair<{{type}}, int>> { new({{key}}, 1), new({{key}}, 2) }); });
            said += "|" + say(() => { var built = new[] { 1, 1 }.ToDictionary(_ => {{key}}); });
            said += "|" + say(() => { var built = new[] { 1 }.ToDictionary(_ => {{key}}, x => x); built.Add({{key}}, 2); });
            said += "|" + say(() => { var read = new Dictionary<{{type}}, int>()[{{key}}]; });
            var last = new Dictionary<{{type}}, int> { [{{key}}] = 1, [{{key}}] = 2 };
            return said + "|" + last[{{key}}] + "," + last.Count + "|" + d.TryAdd({{key}}, 3) + "," + d[{{key}}] + "," + d.Count;
            """;
        // Twice: a number and a date are written in the culture in force.
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types, "pt-BR");
    }

    /// <summary>
    /// The sorted two, over the keys .NET orders: a <c>SortedDictionary</c> names the pair it was handed, whose value is written
    /// as its own type writes it, and a <c>SortedList</c> the key and its parameter.
    /// </summary>
    [SkippableTheory]
    [InlineData("string", "\"a\"")]
    [InlineData("int", "1")]
    [InlineData("(int, int)", "(1, 2)")]
    [InlineData("Hue", "Hue.DeepBlue")]
    [InlineData("double", "1e21")]
    [InlineData("decimal", "1.50m")]
    [InlineData("DateTime", "new DateTime(2026, 1, 2, 3, 4, 5)")]
    public void ASortedOnesKeyIsRefusedInItsTypesWords(string type, string key)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var statements = $$"""
            Func<Action, string> say = act => { try { act(); return "nothing"; } catch (Exception e) { return e.Message; } };
            var d = new SortedDictionary<{{type}}, {{type}}>();
            d.Add({{key}}, {{key}});
            var l = new SortedList<{{type}}, int>();
            l.Add({{key}}, 1);
            var said = say(() => d.Add({{key}}, {{key}})) + "|" + say(() => l.Add({{key}}, 2));
            said += "|" + say(() => { var listed = new SortedDictionary<{{type}}, int> { { {{key}}, 1 }, { {{key}}, 2 } }; });
            said += "|" + say(() => { var named = new SortedDictionary<int, {{type}}> { { 1, {{key}} }, { 1, {{key}} } }; });
            said += "|" + say(() => { var read = new SortedDictionary<{{type}}, int>()[{{key}}]; });
            said += "|" + say(() => { var read = new SortedList<{{type}}, int>()[{{key}}]; });
            var last = new SortedDictionary<{{type}}, int> { [{{key}}] = 1, [{{key}}] = 2 };
            return said + "|" + last[{{key}}] + "," + last.Count + "|" + last.TryAdd({{key}}, 3) + "," + last[{{key}}];
            """;
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types, "pt-BR");
    }

    [SkippableTheory]
    [InlineData("Dictionary<string, int>", "string")]
    [InlineData("Dictionary<Point, int>", "Point")]
    [InlineData("SortedDictionary<string, int>", "string")]
    [InlineData("SortedList<string, int>", "string")]
    public void ANullKeyIsRefused_ByEveryFormThatAdds(string dictionary, string key)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet($$"""
            Func<Action, string> say = act => { try { act(); return "nothing"; } catch (Exception e) { return e.Message; } };
            {{key}} none = null;
            var d = new {{dictionary}}();
            return say(() => d.Add(none, 1)) + "|" + say(() => d.TryAdd(none, 1)) + "|" + say(() => { d[none] = 1; })
                + "|" + say(() => { var listed = new {{dictionary}} { { none, 1 } }; })
                + "|" + say(() => { var written = new {{dictionary}} { [none] = 1 }; }) + "|" + d.Count;
            """, Types);
    }

    [SkippableTheory]
    [InlineData("var p = new KeyValuePair<int, string>(1, \"a\"); return p.Key + p.Value;")]                                         // "1a"
    [InlineData("var p = KeyValuePair.Create(2, \"b\"); var (k, v) = p; return k + v;")]                                            // "2b"
    [InlineData("var p = new KeyValuePair<int, string>(value: \"c\", key: 3); return p.Key + p.Value;")]                            // "3c"
    [InlineData("var p = default(KeyValuePair<int, string>); return p.Key + \"|\" + (p.Value == null);")]                           // "0|True"
    [InlineData("var d = new Dictionary<int, string> { [1] = \"a\" }; return d.Contains(new KeyValuePair<int, string>(1, \"a\"));")] // true
    public void AKeyValuePairBuiltByTheApp_IsThePairADictionaryYields(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }
}
