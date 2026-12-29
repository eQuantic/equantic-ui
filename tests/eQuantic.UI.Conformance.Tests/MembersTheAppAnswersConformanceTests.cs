using System.Text.RegularExpressions;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A member .NET declares and a class of the app's answers for, read through .NET's type: the message of an exception the
/// app derives, the <c>Count</c> of a collection it implements, an enumerator's <c>Current</c>. The app's getter runs as
/// many times as .NET runs it, whatever reads it (#3058): a pattern, which reads each member once for the operation, and
/// the runtime's helpers, which read a count to test its type and again to answer it.
/// </summary>
public class MembersTheAppAnswersConformanceTests
{
    // Every getter the app answers with counts its reads in one tally, which each case starts over.
    private const string Answering = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public static class Tally { public static int N; }
        public class Loud : Exception { public override string Message { get { Tally.N++; return "b"; } } }
        public class Holder { public Exception Error { get; set; } = new Loud(); }
        public class Maker { public Exception Error { get { Tally.N++; return new Loud(); } } }
        public class Cell
        {
            private readonly int _value;
            public Cell(int value) { _value = value; }
            public int Value { get { Tally.N++; return _value; } }
        }
        public class Bag : IReadOnlyCollection<int>
        {
            public int Count { get { Tally.N++; return 3; } }
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; yield return 3; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Row : IReadOnlyList<int>
        {
            public int Count { get { Tally.N++; return 3; } }
            public int this[int index] => index + 1;
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; yield return 3; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Sack : ICollection<int>
        {
            private readonly int[] _items;
            public Sack(params int[] items) { _items = items; }
            public int Count { get { Tally.N++; return _items.Length; } }
            public int Size { get { Tally.N += 100; return 90; } }
            public bool IsReadOnly => false;
            public void Add(int item) { }
            public void Clear() { }
            public bool Contains(int item) => Array.IndexOf(_items, item) >= 0;
            public void CopyTo(int[] array, int arrayIndex) { foreach (var item in _items) array[arrayIndex++] = item; }
            public bool Remove(int item) => false;
            public IEnumerator<int> GetEnumerator() { foreach (var item in _items) yield return item; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Popping : Sack { public Popping(int a, int b) : base(a, b) { } public int Pop() => 0; }
        public class Quiet : ICollection<int>
        {
            int ICollection<int>.Count { get { Tally.N++; return 2; } }
            bool ICollection<int>.IsReadOnly => true;
            void ICollection<int>.Add(int item) { }
            void ICollection<int>.Clear() { }
            bool ICollection<int>.Contains(int item) => false;
            void ICollection<int>.CopyTo(int[] array, int arrayIndex) { array[arrayIndex] = 1; array[arrayIndex + 1] = 2; }
            bool ICollection<int>.Remove(int item) => false;
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Sized : IEnumerable<int>
        {
            public int Size { get { Tally.N++; return 0; } }
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Copying : IReadOnlyList<int>
        {
            public int Count { get { Tally.N++; return 3; } }
            public int this[int index] => index + 1;
            public void CopyTo(int[] array, int arrayIndex) { }
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; yield return 3; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Old : IEnumerable<int>, ICollection
        {
            public int Count { get { Tally.N++; return 2; } }
            public bool IsSynchronized => false;
            public object SyncRoot => this;
            public void CopyTo(Array array, int index) { }
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Hollow : ICollection<int>
        {
            public int Count { get { Tally.N++; return 0; } }
            public bool IsReadOnly => true;
            public void Add(int item) { }
            public void Clear() { }
            public bool Contains(int item) => false;
            public void CopyTo(int[] array, int arrayIndex) { }
            public bool Remove(int item) => false;
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Ledger : ICollection<KeyValuePair<string, int>>
        {
            public int Count { get { Tally.N++; return 1; } }
            public bool IsReadOnly => true;
            public void Add(KeyValuePair<string, int> item) { }
            public void Clear() { }
            public bool Contains(KeyValuePair<string, int> item) => false;
            public void CopyTo(KeyValuePair<string, int>[] array, int arrayIndex) { }
            public bool Remove(KeyValuePair<string, int> item) => false;
            public IEnumerator<KeyValuePair<string, int>> GetEnumerator() { yield return new KeyValuePair<string, int>("a", 1); }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Walk : IEnumerator<int>
        {
            public int Current { get { Tally.N++; return 3; } }
            object IEnumerator.Current => Current;
            public bool MoveNext() => false;
            public void Reset() { }
            public void Dispose() { }
        }
        """;

    /// <summary>A case that answers the reads times ten, plus one when <paramref name="pattern"/> matches.</summary>
    private static (string Name, string Statements) Is(string name, string declared, string pattern) =>
        (name, $"Tally.N = 0; {declared}; var hit = x is {pattern}; return Tally.N * 10 + (hit ? 1 : 0);");

    /// <summary>A case that answers the reads times ten, plus <paramref name="value"/>.</summary>
    private static (string Name, string Statements) Reads(string name, string declared, string value) =>
        (name, $"Tally.N = 0; {declared}; var r = {value}; return Tally.N * 10 + r;");

    private static readonly (string Name, string Statements)[] PatternCases =
    [
        Is("alternatives", "Exception x = new Loud()", "{ Message: \"a\" or \"b\" }"),                                        // 11
        Is("alternatives of patterns", "Exception x = new Loud()", "{ Message: \"a\" } or { Message: \"b\" }"),               // 11
        Is("a path through it", "Exception x = new Loud()", "{ Message.Length: 5 or 1 }"),                                    // 11
        Is("a path that ends in it", "var x = new Holder()", "{ Error.Message: \"a\" or \"b\" }"),                            // 11
        Is("a getter through a getter", "var x = new Maker()", "{ Error.Message: \"a\" or \"b\" }"),                          // 21
        Is("a mention", "Exception x = new Loud()", "{ Message: \"b\" }"),                                                    // 11
        Is("a read-only collection's Count", "IReadOnlyCollection<int> x = new Bag()", "{ Count: 1 or 3 }"),                  // 11
        Is("a read-only list's Count", "IReadOnlyList<int> x = new Row()", "{ Count: > 0 and < 5 }"),                         // 11
        Is("a collection's Count", "ICollection<int> x = new Sack(1, 2)", "{ Count: 1 or 2 }"),                               // 11
        Is("an enumerator's Current", "IEnumerator<int> x = new Walk()", "{ Current: 1 or 3 }"),                              // 11
        Reads("tested and bound", "Exception x = new Loud()", "x is { Message: not null and var m } ? m.Length : 0"),         // 11
        Reads("the arms of a switch expression", "Exception x = new Loud()",
            "x switch { { Message: \"a\" } => 1, { Message: \"b\" } => 2, _ => 0 }"),                                         // 12
        Reads("a guard's own test", "Exception x = new Loud()",
            "x switch { { Message: \"b\" } when x is { Message: \"a\" or \"c\" } => 1, { Message: \"b\" } => 2, _ => 0 }"),   // 22
        ("the sections of a switch statement",
            "Tally.N = 0; Exception x = new Loud(); switch (x) { case { Message: \"a\" }: return Tally.N * 10 + 1; "
            + "case { Message: \"b\" }: return Tally.N * 10 + 2; default: return Tally.N * 10; }"),                           // 12
        ("each evaluation reads it again",
            "Tally.N = 0; Exception x = new Loud(); var hits = 0; "
            + "for (var i = 0; i < 3; i++) if (x is { Message: \"a\" or \"b\" }) hits++; return Tally.N * 10 + hits;"),       // 33
        // A query's clauses are converted as copies that count from their own start, so the two tests start at one place.
        ("a query in the arm of a query's switch",
            "Tally.N = 0; var rows = new[] { new Cell(1), new Cell(5) }; var cols = new[] { new Cell(4), new Cell(9) }; "
            + "var hits = 0; foreach (var hit in from row in rows select row switch { { Value: 1 or 2 } => "
            + "(from col in cols select col is { Value: 3 or 4 }).First(), _ => false }) if (hit) hits++; return Tally.N * 10 + hits;"), // 31
    ];

    /// <summary>
    /// A pattern reads it once for the operation, as .NET's decision graph does. It was read again at every mention where the
    /// value's type is .NET's own, since nothing there says a class of the app's answers.
    /// </summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void APatternReadsItOnce(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Answering, typeAnnotations, PatternCases);

    private static readonly (string Name, string Statements)[] CountCases =
    [
        Reads("a read-only collection's", "IReadOnlyCollection<int> x = new Bag()", "x.Count"),                               // 13
        Reads("a collection's", "ICollection<int> x = new Sack(1, 2)", "x.Count"),                                            // 12
        Reads("behind a null-conditional", "ICollection<int> x = new Sack(1, 2)", "(x?.Count ?? 0)"),                         // 12
        Reads("an index from the end", "IReadOnlyList<int> x = new Row()", "x[^1]"),                                          // 13
        Reads("a set built from it", "ICollection<int> x = new Sack(1, 2)", "new HashSet<int>(x).Count"),                     // 12
        Reads("a queue built from it", "ICollection<int> x = new Sack(1, 2)", "new Queue<int>(x).Count"),                     // 12
        Reads("a stack built from it", "ICollection<int> x = new Sack(1, 2)", "new Stack<int>(x).Count"),                     // 12
        Reads("a set compared with it", "ICollection<int> x = new Sack(1, 2); var set = new HashSet<int> { 1, 2 }",
            "(set.SetEquals(x) ? 1 : 0)"),                                                                                    // 11
        Reads("a queue built from an empty one", "ICollection<int> x = new Sack()", "new Queue<int>(x).Count"),               // 10
        Reads("a stack built from an empty one", "ICollection<int> x = new Sack()", "new Stack<int>(x).Count"),               // 10
        Reads("a dictionary built from it", "ICollection<KeyValuePair<string, int>> x = new Ledger()",
            "new Dictionary<string, int>(x).Count"),                                                                          // 11
        Reads("a set built from what is no ICollection<T>", "IReadOnlyCollection<int> x = new Bag()",
            "new HashSet<int>(x).Count"),                                                                                     // 3: .NET walks it
        // A copy and LINQ ask it as those do (#3064).
        Reads("a list built from it", "ICollection<int> x = new Sack(1, 2)", "new List<int>(x).Count"),                       // 12
        Reads("a list it is added to", "ICollection<int> x = new Sack(1, 2); var list = new List<int> { 5 }; list.AddRange(x)", "list.Count"), // 13
        Reads("a list it is inserted in", "ICollection<int> x = new Sack(1, 2); var list = new List<int> { 5 }; list.InsertRange(0, x)",
            "list[0] * 10 + list.Count"),                                                                                     // 23
        Reads("a sorted set built from it", "ICollection<int> x = new Sack(2, 1)", "new SortedSet<int>(x).Min"),
        Reads("a sorted set that overlaps it", "ICollection<int> x = new Sack(1, 2); var set = new SortedSet<int> { 2 }", "(set.Overlaps(x) ? 1 : 0)"), // 11
        Reads("Count()", "ICollection<int> x = new Sack(1, 2)", "x.Count()"),                                                 // 12
        Reads("Count() of one held as a bare sequence", "IEnumerable<int> x = new Sack(1, 2)", "x.Count()"),                  // 12
        Reads("Count() of one held as itself", "var x = new Sack(1, 2)", "x.Count()"),                                        // 12
        Reads("Count() with a test", "ICollection<int> x = new Sack(1, 2)", "x.Count(item => item > 1)"),                     // 1: .NET walks it
        Reads("Any()", "ICollection<int> x = new Sack(1, 2)", "(x.Any() ? 1 : 0)"),                                           // 11
        Reads("Any() of an empty one", "ICollection<int> x = new Sack()", "(x.Any() ? 1 : 0)"),                               // 10
        Reads("ToList()", "ICollection<int> x = new Sack(1, 2)", "x.ToList().Count"),                                         // 12
        Reads("ToArray()", "ICollection<int> x = new Sack(1, 2)", "x.ToArray().Length"),                                      // 12
        Reads("a walk", "ICollection<int> x = new Sack(1, 2)", "x.Where(item => item > 1).First()"),                          // 2: .NET walks it
        Reads("Count() of what is no ICollection<T>", "IReadOnlyCollection<int> x = new Bag()", "x.Count()"),
        Reads("Any() of what is no ICollection<T>", "IReadOnlyCollection<int> x = new Bag()", "(x.Any() ? 1 : 0)"),
        Reads("a list built from what is no ICollection<T>", "IReadOnlyCollection<int> x = new Bag()", "new List<int>(x).Count"),
        Reads("ToList() of what is no ICollection<T>", "IReadOnlyCollection<int> x = new Bag()", "x.ToList().Count"),
        Reads("Count() of a read-only list of the app's", "IReadOnlyList<int> x = new Row()", "x.Count()"),
        Reads("Any() of a read-only list of the app's", "IReadOnlyList<int> x = new Row()", "(x.Any() ? 1 : 0)"),
        // What a class is says whether .NET asks it, never a member it happens to have.
        Reads("Count() of a sequence with a Size", "IEnumerable<int> x = new Sized()", "x.Count()"),                          // 2
        Reads("Any() of a sequence with a Size of none", "IEnumerable<int> x = new Sized()", "(x.Any() ? 1 : 0)"),            // 1
        Reads("ToList() of a sequence with a Size", "IEnumerable<int> x = new Sized()", "x.ToList().Count"),                  // 2
        Reads("a list built from a read-only list with a CopyTo", "IReadOnlyList<int> x = new Copying()", "new List<int>(x).Count"), // 3
        Reads("Any() of a read-only list with a CopyTo", "IReadOnlyList<int> x = new Copying()", "(x.Any() ? 1 : 0)"),        // 1
        Reads("a list built from a collection with a Pop", "ICollection<int> x = new Popping(1, 2)", "new List<int>(x).Count"), // 12
        Reads("Count() of a collection with a Pop", "IEnumerable<int> x = new Popping(1, 2)", "x.Count()"),                   // 12
        Reads("Count() of one whose Count is the interface's alone", "ICollection<int> x = new Quiet()", "x.Count()"),        // 12
        Reads("a list built from one whose Count is the interface's alone", "ICollection<int> x = new Quiet()", "new List<int>(x).Count"), // 12
        Reads("Count() of one with no type argument", "IEnumerable<int> x = new Old()", "x.Count()"),                         // 12
        Reads("Any() of one with no type argument", "IEnumerable<int> x = new Old()", "(x.Any() ? 1 : 0)"),                   // 11
        Reads("a list built from one with no type argument", "IEnumerable<int> x = new Old()", "new List<int>(x).Count"),     // 2
        Reads("a linked list built from it", "ICollection<int> x = new Sack(1, 2)", "new LinkedList<int>(x).Count"),          // 2: .NET walks it
        // The operators that ask it, each as .NET's does.
        Reads("ToList() of a read-only list held as one", "IReadOnlyList<int> x = new Row()", "x.ToList().Count"),            // 3
        Reads("ToArray() of a read-only list held as one", "IReadOnlyList<int> x = new Row()", "x.ToArray().Length"),         // 3
        Reads("Any() of a walked one before it", "IEnumerable<int> x = new Bag(); IEnumerable<int> y = new Sack(1, 2)", "(x.Concat(y).Any() ? 1 : 0)"), // 1
        Reads("Any() of it before a walked one", "IEnumerable<int> x = new Sack(1, 2); IEnumerable<int> y = new Bag()", "(x.Concat(y).Any() ? 1 : 0)"), // 11
        Reads("Count() of two of them", "IEnumerable<int> x = new Sack(1, 2); IEnumerable<int> y = new Sack(3)", "x.Concat(y).Count()"), // 23
        Reads("Count() of it and one more", "IEnumerable<int> x = new Sack(1, 2)", "x.Append(3).Count()"),                    // 13
        Reads("Count() of one more and it", "IEnumerable<int> x = new Sack(1, 2)", "x.Prepend(3).Count()"),                   // 13
        // A projection's elements are counted, and not projected, beside another sequence.
        ("Count() of a projection and more", "var n = 0; return new List<int> { 1, 2 }.Select(i => { n++; return i; }).Concat(new[] { 9 }).Count() * 10 + n;"), // 30
        ("Count() of more and a projection", "var n = 0; return new[] { 9 }.Concat(new List<int> { 1, 2 }.Select(i => { n++; return i; })).Count() * 10 + n;"), // 30
        ("Count() of two projections, one of them walked", "var n = 0; return new List<int> { 1, 2 }.Select(i => { n++; return i; })"
            + ".Concat(new List<int> { 3, 4 }.Where(i => i > 3).Select(i => { n += 10; return i; })).Count() * 100 + n;"),                                     // 310
        // .NET counts each one past the second by itself, the projection run, and knows them all without a walk only where each is an ICollection<T>.
        ("Count() of three, the last a projection", "var n = 0; return new[] { 1 }.Concat(new[] { 2 }).Concat(new List<int> { 3, 4 }.Select(i => { n++; return i; })).Count() * 10 + n;"), // 42
        ("Count() of three, the first a projection", "var n = 0; return new List<int> { 3, 4 }.Select(i => { n++; return i; }).Concat(new[] { 1 }).Concat(new[] { 2 }).Count() * 10 + n;"), // 40
        ("Any() of three, the last a projection", "var n = 0; return (new List<int>().Concat(new List<int>()).Concat(new List<int> { 3 }.Select(i => { n++; return i; })).Any() ? 10 : 0) + n;"), // 11
        ("three walked in order", "return string.Join(\",\", new[] { 1 }.Concat(new List<int> { 2, 3 }).Concat(new[] { 4 }).Concat(new List<int>()).Concat(new[] { 5 }));"),
        ("three left at the second", "var n = 0; return new[] { 1 }.Concat(new List<int> { 2, 3 }).Concat(new[] { 4 }.Select(i => { n++; return i; })).First(i => i == 2) * 10 + n;"), // 20
        Reads("Count() of three, one of them walked", "IEnumerable<int> x = new Sack(1, 2); IEnumerable<int> y = new Bag(); IEnumerable<int> z = new[] { 9 }", "x.Concat(y).Concat(z).Count()"), // 16
        Reads("Count() of one and two", "IEnumerable<int> x = new Sack(1, 2); IEnumerable<int> y = new Bag(); IEnumerable<int> z = new[] { 9 }", "z.Concat(x.Concat(y)).Count()"),
        Reads("Count() of four of them", "IEnumerable<int> x = new Sack(1, 2)", "x.Concat(x).Concat(x).Concat(x).Count()"),   // 48
        Reads("Any() of three of them", "IEnumerable<int> x = new Sack(1, 2)", "(x.Concat(x).Concat(x).Any() ? 1 : 0)"),      // 31
        Reads("Any() of three, one of them walked", "IEnumerable<int> x = new Sack(1, 2); IEnumerable<int> y = new Bag()", "(x.Concat(x).Concat(y).Any() ? 1 : 0)"),
        Reads("Any() of it and one more", "IEnumerable<int> x = new Sack(1, 2)", "(x.Append(3).Any() ? 1 : 0)"),              // 11
        Reads("Any() of one with no type argument and one more", "IEnumerable<int> x = new Old()", "(x.Append(3).Any() ? 1 : 0)"),    // 1
        Reads("Any() of one more and one with no type argument", "IEnumerable<int> x = new Old()", "(x.Prepend(3).Any() ? 1 : 0)"),   // 1
        // A sorted set asks an ICollection with no type argument, and an ICollection<T> only where it asks whether they overlap.
        Reads("a sorted set over one with no type argument", "IEnumerable<int> x = new Old(); var set = new SortedSet<int> { 1, 2, 3 }", "(set.IsSupersetOf(x) ? 1 : 0)"), // 11
        Reads("a sorted set properly over one with no type argument", "IEnumerable<int> x = new Old(); var set = new SortedSet<int> { 1, 2, 3 }", "(set.IsProperSupersetOf(x) ? 1 : 0)"),
        Reads("an empty sorted set under one with no type argument", "IEnumerable<int> x = new Old(); var set = new SortedSet<int>()", "(set.IsProperSubsetOf(x) ? 1 : 0)"),
        Reads("a sorted set over it", "IEnumerable<int> x = new Sack(1, 2); var set = new SortedSet<int> { 1, 2, 3 }", "(set.IsSupersetOf(x) ? 1 : 0)"), // 1
        Reads("an empty sorted set under it", "IEnumerable<int> x = new Sack(1, 2); var set = new SortedSet<int>()", "(set.IsProperSubsetOf(x) ? 1 : 0)"),
        Reads("a dictionary of one that says it holds none", "ICollection<int> x = new Hollow()", "x.ToDictionary(item => item).Count"), // 10
        Reads("a sorted set that overlaps one that says it holds none", "ICollection<int> x = new Hollow(); var set = new SortedSet<int> { 2 }", "(set.Overlaps(x) ? 1 : 0)"), // 10
        Reads("a dictionary of it", "ICollection<int> x = new Sack(1, 2)", "x.ToDictionary(item => item).Count"),             // 12
        Reads("two of them compared", "ICollection<int> x = new Sack(1, 2); ICollection<int> y = new Sack(1, 2)", "(x.SequenceEqual(y) ? 1 : 0)"), // 21
        Reads("two of different counts compared", "ICollection<int> x = new Sack(1, 2); ICollection<int> y = new Sack(1)", "(x.SequenceEqual(y) ? 1 : 0)"), // 20
        Reads("it put in order", "ICollection<int> x = new Sack(2, 1)", "x.OrderBy(item => item).ToList()[0]"),               // 11
        Reads("the first of it in order", "ICollection<int> x = new Sack(2, 1)", "x.OrderBy(item => item).First()"),          // 1
        Reads("a sorted set that keeps what only one of them holds",
            "ICollection<int> x = new Sack(1, 2); var set = new SortedSet<int> { 2, 3 }; set.SymmetricExceptWith(x)", "set.Count"), // 12
    ];

    /// <summary>
    /// The runtime reads a <c>Count</c> once, and only where .NET does: a set, a queue and a stack size themselves by an
    /// <c>ICollection&lt;T&gt;</c>'s, and walk any other sequence without asking it.
    /// </summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRuntimeReadsACountOnce(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Answering, typeAnnotations, CountCases);

    /// <summary>
    /// No class of the build says who answers: a library, and the SDK's own components, are compiled before the app that
    /// hands them its class. So a member another class may answer for is held wherever a pattern mentions it twice, with
    /// none in sight.
    /// </summary>
    [Theory]
    [InlineData("var e = new System.Exception(\"b\"); return e is { Message: \"a\" or \"b\" };", "[$0.message]")]
    [InlineData("IReadOnlyList<int> xs = new List<int> { 1 }; return xs is { Count: 1 or 3 };", "[$eq.collections.count($0)]")]
    public void AMemberAnotherClassMayAnswerFor_IsHeldWithNoSuchClassInTheBuild(string statements, string held) =>
        Transpiler.TranspileStatements(statements).Should().Contain(held).And.MatchRegex(@"let \$p\d+_\d+");

    /// <summary>
    /// A member mentioned once is written where the pattern reads it, whoever answers for it: nothing can read it twice, so
    /// <c>{ Count: &gt; 0 }</c> costs what a plain read does.
    /// </summary>
    [Theory]
    [InlineData("var e = new System.Exception(\"b\"); return e is { Message: \"b\" };", "e.message === 'b'")]
    [InlineData("IReadOnlyList<int> xs = new List<int> { 1 }; return xs is { Count: > 0 };", "$eq.collections.count(xs) > 0")]
    [InlineData("var c = new Counter(); return c is { Value: 2 };", "c.value === 2")]
    [InlineData("var c = new Counter(); return c is { Value: var v } ? v : 0;", "v = c.value")]
    [InlineData("var c = new Counter(); return c switch { { Value: 2 } => 1, _ => 0 };", ".value === 2")]
    [InlineData("var c = new Counter(); return c is { Value: _ };", "c != null")]
    public void AMemberMentionedOnce_IsWrittenInPlace(string statements, string read) =>
        Transpiler.TranspileStatements(statements, "class Counter { public int Reads; public int Value { get { Reads++; return 1; } } }")
            .Should().Contain(read).And.NotMatchRegex(@"\$p\d+_\d+");

    /// <summary>A string of the app's that spells the name a member is read by is text, and stays as it was written.</summary>
    [Fact]
    public void AStringThatSpellsTheName_IsLeftAsItIs()
    {
        const string Statements = "var e = new System.Exception(\"b\"); return e is { Message: \"spelled\" or \"b\" };";
        var name = Regex.Match(Transpiler.TranspileStatements(Statements), @"\$p\d+_\d+").Value;

        name.Should().NotBeEmpty();
        Transpiler.TranspileStatements(Statements.Replace("spelled", name)).Should().Contain($"'{name}'");
    }
}
