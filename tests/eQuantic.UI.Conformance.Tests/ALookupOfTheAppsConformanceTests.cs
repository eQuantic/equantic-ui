using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A class of the app's held as an <c>ILookup</c> answers through its own members, and what <c>ToLookup</c> makes
/// through its groups, whichever of the two the value is when the member is read (#3306). Every read was written for the
/// array of groups: over a class, <c>Count</c> was undefined, and <c>Contains</c> and the indexer threw.
/// </summary>
public class ALookupOfTheAppsConformanceTests
{
    private const string Source =
        """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public sealed class Tags : ILookup<string, int>
        {
            public int Asked;
            public int Count => 2;
            public bool Contains(string key) { Asked++; return key is null or "a"; }
            public IEnumerable<int> this[string key] => key == "a" ? new[] { 1, 2 } : new int[0];
            public IEnumerator<IGrouping<string, int>> GetEnumerator() { foreach (var group in new[] { 1, 2 }.GroupBy(n => "a")) yield return group; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public sealed class Hidden : ILookup<string, int>
        {
            public string Contains(string key) => "its own";
            int ILookup<string, int>.Count => 5;
            bool ILookup<string, int>.Contains(string key) => key == "h";
            IEnumerable<int> ILookup<string, int>.this[string key] => new[] { 7 };
            IEnumerator<IGrouping<string, int>> IEnumerable<IGrouping<string, int>>.GetEnumerator() { foreach (var group in new[] { 7 }.GroupBy(n => "h")) yield return group; }
            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<IGrouping<string, int>>)this).GetEnumerator();
        }
        public static class Held
        {
            public static int Reads;
            public static ILookup<string, int> Own() => new Tags();
            public static ILookup<string, int> Explicit() => new Hidden();
            public static ILookup<string, int> Made() => new[] { 1, 2, 3 }.ToLookup(n => n == 3 ? "c" : "a");
            public static ILookup<string, int> None() => null;
            public static ILookup<string, int> Once() { Reads++; return Own(); }
            public static string Key() { Reads++; return "a"; }
            public static string Counted(ILookup<string, int> held) => held.Count + "|" + (held is { Count: > 1 });
            public static string Contained(ILookup<string, int> held) => held.Contains("a") + "|" + held.Contains("z") + "|" + held.Contains("h");
            public static string Listed(ILookup<string, int> held)
            {
                var said = "";
                foreach (var number in held["a"]) said += number + ",";
                return said + held["z"].Count() + "|" + string.Join("-", held["a"].Select(n => n * 2));
            }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALookupHeldAsTheInterface_AnswersAsWhatItIs(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("Count of the app's", "return Held.Counted(Held.Own());"),
            ("Count of an explicit one", "return Held.Counted(Held.Explicit());"),
            ("Count of ToLookup's", "return Held.Counted(Held.Made());"),
            ("Contains of the app's", "return Held.Contained(Held.Own());"),
            ("Contains of an explicit one", "return Held.Contained(Held.Explicit());"),
            ("Contains of ToLookup's", "return Held.Contained(Held.Made());"),
            ("the indexer of the app's", "return Held.Listed(Held.Own());"),
            ("the indexer of an explicit one", "return Held.Listed(Held.Explicit());"),
            ("the indexer of ToLookup's", "return Held.Listed(Held.Made());"),
            ("a null key", "return Held.Own().Contains(null) + \"|\" + Held.Made().Contains(null);"));
    }

    /// <summary>The receiver and the key are read once each, though the value is asked twice what it is.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheReceiverAndTheKey_AreReadOnce(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("Contains", "Held.Reads = 0; var found = Held.Once().Contains(Held.Key()); return found + \"|\" + Held.Reads;"),
            ("the indexer", "Held.Reads = 0; var found = Held.Once()[Held.Key()].Count(); return found + \"|\" + Held.Reads;"),
            ("Contains asks the class once", "var tags = new Tags(); ILookup<string, int> held = tags; held.Contains(\"a\"); return tags.Asked;"));
    }

    /// <summary>A null lookup throws where a member is read through it, and answers null behind <c>?.</c>.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANullLookup_AnswersAsDotNetDoes(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("Count", "return Held.None().Count;"),
            ("Contains", "return Held.None().Contains(\"a\");"),
            ("the indexer", "return Held.None()[\"a\"].Count();"),
            ("caught", "try { return Held.None().Contains(\"a\") ? 1 : 0; } catch (NullReferenceException) { return -1; }"),
            ("?.Count", "return (Held.None()?.Count == null) + \"|\" + Held.Own()?.Count + \"|\" + Held.Made()?.Count;"),
            ("?.Contains", "return (Held.None()?.Contains(\"a\") == null) + \"|\" + Held.Own()?.Contains(\"a\") + \"|\" + Held.Made()?.Contains(\"z\");"),
            ("?[]", "return (Held.None()?[\"a\"] == null) + \"|\" + Held.Own()?[\"a\"].Count() + \"|\" + Held.Made()?[\"a\"].Count();"));
    }
}
