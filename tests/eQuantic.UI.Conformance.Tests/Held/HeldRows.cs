namespace eQuantic.UI.Conformance.Tests.Held;

/// <summary>What the pages of <see cref="HeldApp"/> hold, one page for each group of rows.</summary>
internal static class HeldRows
{
    /// <summary>The types of the app's own the rows use.</summary>
    public const string Types =
        """
        public enum Status { Open, InProgress }

        [Flags]
        public enum Rights { None = 0, Read = 1, Write = 2 }

        public interface INamed { string Name { get; } }

        public abstract record Animal(string Name) : INamed;

        public sealed record Dog(string Name, long Legs) : Animal(Name) { public long Paws() => Legs + 1; }

        public sealed record Note(string Name, long Size, DateOnly Day);

        public struct Spot { public int X { get; set; } public int Twice() => X * 2; }

        public sealed class Tray { public long Weight { get; set; } public List<Note> Notes { get; set; } = []; }

        public sealed class Crate<T> { public T? Value { get; set; } }

        public sealed record Stamp<T>(T Value);
        """;

    public static readonly IReadOnlyDictionary<string, HeldRow[]> Pages = new Dictionary<string, HeldRow[]>
    {
        // Each case #3165 measured, as it wrote it.
        ["Reported"] =
        [
            new("pair", "new KeyValuePair<string, int>(\"a\", 1)", "KeyValuePair<string, int>", "((KeyValuePair<string, int>)@x).Key", "((KeyValuePair<string, int>)@x).Value + 1"),
            new("long", "9007199254740993L", "long", "(long)@x + 1"),
            new("date", "new DateOnly(2026, 12, 31)", "DateOnly", "((DateOnly)@x).AddDays(1).Year"),
            new("tuple", "(1, 2)", "ValueTuple<int, int>", "((ValueTuple<int, int>)@x).Item1"),
            new("price", "2.50m", "decimal", "(decimal)@x * 2"),
        ],

        // One for each of .NET's own values (ActionTypes.Values).
        ["Values"] =
        [
            new("bool", "true", "bool", "!(bool)@x"),
            new("char", "'k'", "char", "char.ToUpperInvariant((char)@x)"),
            new("string", "\"tea\"", "string", "((string)@x).Length"),
            new("sbyte", "(sbyte)-3", "sbyte", "(sbyte)@x + 1"),
            new("byte", "(byte)4", "byte", "(byte)@x + 1"),
            new("short", "(short)3", "short", "(short)@x + 1"),
            new("ushort", "(ushort)3", "ushort", "(ushort)@x + 1"),
            new("int", "7", "int", "(int)@x + 1"),
            new("uint", "7u", "uint", "(uint)@x + 1"),
            new("long", "9007199254740993L", "long", "(long)@x + 1"),
            new("ulong", "18446744073709551615UL", "ulong", "(ulong)@x - 1"),
            new("float", "0.1f", "float", "(float)@x * 3"),
            new("double", "2.5", "double", "(double)@x * 2"),
            new("decimal", "2.50m", "decimal", "(decimal)@x * 2"),
            new("dateTime", "new DateTime(2026, 12, 31, 10, 20, 30, DateTimeKind.Utc)", "DateTime", "((DateTime)@x).AddDays(1).Year", "((DateTime)@x).Kind"),
            new("dateTimeOffset", "new DateTimeOffset(2026, 12, 31, 10, 20, 30, TimeSpan.FromHours(2))", "DateTimeOffset", "((DateTimeOffset)@x).Offset.Hours"),
            new("dateOnly", "new DateOnly(2026, 12, 31)", "DateOnly", "((DateOnly)@x).AddDays(1).Year"),
            new("timeOnly", "new TimeOnly(10, 20)", "TimeOnly", "((TimeOnly)@x).Hour"),
            new("timeSpan", "new TimeSpan(1, 2, 3)", "TimeSpan", "((TimeSpan)@x).TotalMinutes"),
            new("guid", "new Guid(\"0f8fad5b-d9cb-469f-a165-70867728950e\")", "Guid", "((Guid)@x).ToString().Length", "((Guid)@x).ToString(\"N\")", "@x is string"),
            new("uri", "new Uri(\"https://a.b/c\")"),
            new("version", "new Version(1, 2, 3)"),
        ],

        // The numbers JSON has no word for.
        ["Unsaid"] =
        [
            new("nan", "double.NaN", null, "double.IsNaN((double)@x)"),
            new("infinite", "double.PositiveInfinity", null, "(double)@x > 1"),
            new("least", "float.NegativeInfinity", null, "(float)@x < 1"),
            new("whole", "2.0", "double", "(double)@x / 4"),
            new("nothing", "(object?)null", null, "@x == null", "@x is null"),
        ],

        // An enum and what the app declares.
        ["Own"] =
        [
            new("status", "Status.InProgress", "Status", "(Status)@x == Status.InProgress", "(int)(Status)@x"),
            new("rights", "Rights.Read | Rights.Write", "Rights", "((Rights)@x).HasFlag(Rights.Write)"),
            new("dog", "new Dog(\"Rex\", 9007199254740993L)", "Dog", "((Dog)@x).Legs + 1", "((Dog)@x).Paws()", "((Animal)@x).Name", "@x is Animal", "@x is Animal { Name: \"Rex\" }"),
            new("note", "new Note(\"n\", 9007199254740993L, new DateOnly(2026, 12, 31))", "Note", "((Note)@x).Size + 1", "((Note)@x).Day.AddDays(1).Year", "((Note)@x with { Name = \"m\" }).Name"),
            new("spot", "new Spot { X = 3 }", "Spot", "((Spot)@x).Twice()"),
            new("tray", "new Tray { Weight = 9007199254740993L, Notes = [new(\"n\", 1, new DateOnly(2026, 12, 31))] }", null, "((Tray)@x).Weight + 1", "((Tray)@x).Notes[0].Day.AddDays(1).Year"),
            new("crate", "new Crate<int> { Value = 3 }", null, "((Crate<int>)@x).Value + 1"),
            new("stamp", "new Stamp<Status>(Status.InProgress)", null, "((Stamp<Status>)@x).Value == Status.InProgress"),
            // A test of the type is refused at build: the browser holds a colour as its members alone (#3163).
            new("color", "new Color(1, 2, 3, 200)", null, "((Color)@x).R"),
            new("asked", "new Dog(\"Rex\", 4)", null, "(@x as Dog)?.Name", "(@x as Note)?.Name ?? \"no note\"", "((INamed)@x).Name"),
            new("switched", "new DateOnly(2026, 12, 31)", null, "@x switch { DateOnly day => day.AddDays(1).Year, long total => (int)total, _ => 0 }"),
        ],

        // What the page only shows: its code names the type where the value is put, and nowhere else.
        ["Shown"] =
        [
            new("status", "Status.InProgress"),
            new("rights", "Rights.Read | Rights.Write"),
            new("note", "new Note(\"n\", 9007199254740993L, new DateOnly(2026, 12, 31))"),
            new("day", "new DateOnly(2026, 12, 31)"),
            new("float", "0.1f"),
            new("pair", "new KeyValuePair<Status, long>(Status.InProgress, 9007199254740993L)"),
            new("tuple", "(Status.InProgress, 'k', 2.50m)"),
            new("bag", "new { Name = \"n\", Size = 9007199254740993L, Status = Status.InProgress }"),
        ],

        // What holds other values.
        ["Holding"] =
        [
            new("mixed", "(Status.InProgress, 'k', 2.50m)", "ValueTuple<Status, char, decimal>", "((ValueTuple<Status, char, decimal>)@x).Item1 == Status.InProgress", "((ValueTuple<Status, char, decimal>)@x).Item3 * 2"),
            new("longs", "new List<long> { 9007199254740993L }", "List<long>", "((List<long>)@x)[0] + 1") { Prints = false },
            new("texts", "new List<string> { \"a\", \"b\" }", "List<string>", "((List<string>)@x).Count", "string.Join(\"+\", (List<string>)@x)", "((IEnumerable<string>)@x).First()") { Prints = false },
            // An array is one JavaScript array whatever it holds, so a test of its type is refused at build (#3163).
            new("array", "new[] { 3, 1 }", null, "((int[])@x)[0]", "((int[])@x).Length") { Prints = false },
            new("dates", "new[] { new DateOnly(2026, 12, 31) }", null, "((DateOnly[])@x)[0].AddDays(1).Year") { Prints = false },
            new("set", "new HashSet<string> { \"a\" }", "HashSet<string>", "((HashSet<string>)@x).Contains(\"a\")") { Prints = false },
            new("map", "new Dictionary<string, int> { [\"a\"] = 1 }", "Dictionary<string, int>", "((Dictionary<string, int>)@x)[\"a\"] + 1") { Prints = false },
            new("numbered", "new Dictionary<int, Note> { [1] = new(\"n\", 1, new DateOnly(2026, 12, 31)) }", "Dictionary<int, Note>", "((Dictionary<int, Note>)@x)[1].Day.AddDays(1).Year") { Prints = false },
            new("sorted", "new SortedDictionary<string, long> { [\"b\"] = 2, [\"a\"] = 9007199254740993L }", "SortedDictionary<string, long>", "((SortedDictionary<string, long>)@x).First().Key", "((SortedDictionary<string, long>)@x)[\"a\"] + 1") { Prints = false },
            new("notes", "new List<Note> { new(\"n\", 9007199254740993L, new DateOnly(2026, 12, 31)) }", "List<Note>", "((List<Note>)@x)[0].Size + 1") { Prints = false },
            new("objects", "new List<object> { 1, \"a\", 2.5m, 9007199254740993L, Status.InProgress }", "List<object>", "((List<object>)@x)[1]", "(decimal)((List<object>)@x)[2] * 2", "(long)((List<object>)@x)[3] + 1", "((List<object>)@x)[4]") { Prints = false },
        ],

        // A type that says no more of the value than object does.
        ["Faces"] =
        [
            new("comparable", "9007199254740993L", "long", "(long)@x + 1") { Held = "IComparable" },
            new("same", "9007199254740993L", "long", "@x.Equals(9007199254740993L)", "(long)@x + 1") { Held = "IEquatable<long>" },
            new("typed", "new DateOnly(2026, 12, 31)", "DateOnly", "((DateOnly)@x).AddDays(1).Year") { Held = "IComparable<DateOnly>" },
            new("formatted", "2.50m", "decimal", "(decimal)@x * 2") { Held = "IFormattable" },
            new("struct", "new Spot { X = 3 }", "Spot", "((Spot)@x).Twice()") { Held = "ValueType" },
            new("enum", "Status.InProgress", "Status", "(Status)@x == Status.InProgress") { Held = "Enum" },
        ],

        // What a visitor typed, whose own members are called as the server's mark is.
        ["Visitors"] =
        [
            new("bag", "new Dictionary<string, object> { [\"n\"] = 9007199254740993L, [\"$held\"] = \"System.Int64\", [\"value\"] = \"1\" }", "Dictionary<string, object>",
                "(long)((Dictionary<string, object>)@x)[\"n\"] + 1", "((Dictionary<string, object>)@x)[\"$held\"]", "((Dictionary<string, object>)@x).Count") { Prints = false },
            new("nested", "new Dictionary<string, object> { [\"in\"] = new Dictionary<string, object> { [\"$held\"] = \"System.DateOnly\", [\"value\"] = \"2026-01-01\" } }", null,
                "((Dictionary<string, object>)((Dictionary<string, object>)@x)[\"in\"])[\"$held\"]", "((Dictionary<string, object>)((Dictionary<string, object>)@x)[\"in\"])[\"value\"]") { Prints = false },
            new("declared", "new() { [\"$held\"] = \"System.Int64\", [\"value\"] = \"1\" }", null, "@x[\"$held\"]", "@x.Count") { Held = "Dictionary<string, object>", Prints = false },
            new("texts", "new() { [\"$held\"] = \"System.Int64\", [\"value\"] = \"1\" }", null, "@x[\"$held\"]", "@x.Count") { Held = "Dictionary<string, string>", Prints = false },
            new("node", "JsonNode.Parse(\"{\\\"$held\\\":\\\"System.Int64\\\",\\\"value\\\":\\\"1\\\"}\")!", null, "(string)((JsonNode)@x)[\"$held\"]!") { Prints = false },
            new("list", "new List<object> { new Dictionary<string, object> { [\"$held\"] = \"\", [\"value\"] = 1 } }", null, "((Dictionary<string, object>)((List<object>)@x)[0])[\"value\"]") { Prints = false },
        ],
    };
}
