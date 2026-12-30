using System.Text.Json;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Server;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// Each type of .NET's a Server Action may take (<c>ActionTypes</c>) reaches it whole: the value a page builds, as
/// the browser writes it in a request, is read by the endpoint as the value C# built (#3166).
/// </summary>
public class ActionArgumentConformanceTests
{
    public static TheoryData<Type, string> Built { get; } = new()
    {
        { typeof(bool), "true" },
        { typeof(char), "'é'" },
        { typeof(string), "\"a\\n\\\"é\\u2028\"" },
        { typeof(sbyte), "(sbyte)-128" },
        { typeof(byte), "(byte)255" },
        { typeof(short), "(short)-32768" },
        { typeof(ushort), "(ushort)65535" },
        { typeof(int), "int.MinValue" },
        { typeof(uint), "uint.MaxValue" },
        { typeof(long), "long.MinValue" },
        { typeof(ulong), "ulong.MaxValue" },
        { typeof(float), "0.1f" },
        { typeof(double), "-1.25e-7" },
        { typeof(decimal), "79228162514264337593543950.10m" },
        { typeof(DateTime), "new DateTime(2026, 12, 31, 23, 59, 58, DateTimeKind.Utc).AddTicks(1234567)" },
        { typeof(DateTime), "new DateTime(2026, 12, 31)" },
        { typeof(DateTimeOffset), "new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.FromHours(-3.5)).AddTicks(1)" },
        { typeof(DateOnly), "new DateOnly(2026, 12, 31)" },
        { typeof(DateOnly), "DateOnly.MinValue" },
        { typeof(TimeOnly), "new TimeOnly(23, 59, 58, 7)" },
        { typeof(TimeOnly), "new TimeOnly(9, 30)" },
        { typeof(TimeSpan), "TimeSpan.FromDays(-1.5)" },
        { typeof(Guid), "new Guid(\"0f8fad5b-d9cb-469f-a165-70867728950e\")" },
        { typeof(int?), "(int?)null" },
        { typeof(DateOnly?), "(DateOnly?)new DateOnly(2026, 2, 28)" },
        { typeof(KeyValuePair<string, long>), "new KeyValuePair<string, long>(\"a\", 9007199254740993)" },
        { typeof((DateOnly, string)), "(new DateOnly(2026, 12, 31), \"a\")" },
        { typeof((int, int, int)), "(1, 2, 3)" },
        { typeof((int, int, int, int)), "(1, 2, 3, 4)" },
        { typeof((int, int, int, int, int)), "(1, 2, 3, 4, 5)" },
        { typeof((int, int, int, int, int, int)), "(1, 2, 3, 4, 5, 6)" },
        { typeof((int, int, int, int, int, int, int)), "(1, 2, 3, 4, 5, 6, 7)" },
        { typeof((int, int, int, int, int, int, int, TimeOnly)), "(1, 2, 3, 4, 5, 6, 7, new TimeOnly(9, 30))" },
        { typeof((int, int, int, int, int, int, int, TimeOnly, decimal)), "(1, 2, 3, 4, 5, 6, 7, new TimeOnly(9, 30), 1.50m)" },
        { typeof(int[]), "new[] { 3, 1, 2 }" },
        { typeof(DateOnly[]), "new[] { new DateOnly(2026, 12, 31), new DateOnly(2025, 1, 1) }" },
        { typeof(DayOfWeek), "DayOfWeek.Friday" },
        { typeof(IEnumerable<int>), "new List<int> { 3, 1, 2 }.Where(each => each > 1)" },
        { typeof(ICollection<string>), "new List<string> { \"b\", \"a\" }" },
        { typeof(IReadOnlyCollection<long>), "new List<long> { 9007199254740993, 1 }" },
        { typeof(List<decimal>), "new List<decimal> { 1.50m, 0.1m }" },
        { typeof(IList<string>), "new List<string> { \"b\", \"a\" }" },
        { typeof(IReadOnlyList<DateOnly>), "new List<DateOnly> { new DateOnly(2026, 12, 31) }" },
        { typeof(HashSet<string>), "new HashSet<string> { \"b\", \"a\", \"b\" }" },
        { typeof(HashSet<DateOnly>), "new HashSet<DateOnly> { new DateOnly(2026, 12, 31), new DateOnly(2025, 1, 1) }" },
        { typeof(ISet<long>), "new HashSet<long> { 9007199254740993, 1 }" },
        { typeof(SortedSet<string>), "new SortedSet<string> { \"b\", \"a\" }" },
        { typeof(Queue<int>), "new Queue<int>(new[] { 3, 1, 2 })" },
        { typeof(Stack<int>), "new Stack<int>(new[] { 3, 1, 2 })" },
        { typeof(List<Stack<string>>), "new List<Stack<string>> { new Stack<string>(new[] { \"b\", \"a\" }), new Stack<string>() }" },
        { typeof(LinkedList<int>), "new LinkedList<int>(new[] { 3, 1, 2 })" },
        { typeof(Dictionary<int, string>), "new Dictionary<int, string> { [3] = \"c\", [1] = \"a\" }" },
        { typeof(IDictionary<string, long>), "new Dictionary<string, long> { [\"b\"] = 9007199254740993, [\"1\"] = 1 }" },
        { typeof(IReadOnlyDictionary<DateOnly, decimal>), "new Dictionary<DateOnly, decimal> { [new DateOnly(2026, 12, 31)] = 1.50m }" },
        { typeof(SortedDictionary<int, string>), "new SortedDictionary<int, string> { [3] = \"c\", [1] = \"a\" }" },
        { typeof(SortedList<string, TimeSpan>), "new SortedList<string, TimeSpan> { [\"b\"] = TimeSpan.FromMinutes(90), [\"a\"] = TimeSpan.Zero }" },
    };

    /// <summary>What a page holds only because the server sent it: the browser builds none, and sends the text it was sent.</summary>
    public static TheoryData<Type, object> Sent { get; } = new()
    {
        { typeof(Uri), new Uri("https://app.test/a%20b?c=é#d") },
        { typeof(Uri), new Uri("/orders/7", UriKind.Relative) },
        { typeof(Version), new Version(10, 0, 9) },
    };

    [Theory]
    [MemberData(nameof(Built))]
    public void AValueThePageBuilds_ReachesTheActionWhole(Type type, string value)
    {
        var (written, built) = ConformanceRunner.AnswersOf($"return {value};");

        using var argument = JsonDocument.Parse(written);
        var read = ServerActionsEndpoint.ReadArgument(argument.RootElement, type);

        DotNetEvaluator.ToJson(read).Should().Be(built, "the action is handed the value the page built, written {0}", written);
        if (read is not null) read.Should().BeAssignableTo(type);
    }

    [Theory]
    [MemberData(nameof(Sent))]
    public void AValueTheServerSent_ComesBackWhole(Type type, object value)
    {
        using var argument = JsonDocument.Parse(JsonSerializer.Serialize(value, type, EqJson.Options));

        argument.RootElement.ValueKind.Should().Be(JsonValueKind.String, "the page holds a text, which it sends as it is");
        var read = ServerActionsEndpoint.ReadArgument(argument.RootElement, type);
        read.Should().Be(value);
        // Two that differ in their fragment alone are one Uri to Equals.
        if (value is Uri sent) ((Uri)read!).OriginalString.Should().Be(sent.OriginalString);
    }

    /// <summary>The one value of the list a page builds and an action is not handed: a <c>byte[]</c> crosses as text from the server
    /// and as numbers from the page. It goes with #2848.</summary>
    [Fact]
    public void BytesThePageBuilds_AreStillRefused()
    {
        var (written, _) = ConformanceRunner.AnswersOf("return new byte[] { 1, 2 };");
        using var argument = JsonDocument.Parse(written);

        var read = () => ServerActionsEndpoint.ReadArgument(argument.RootElement, typeof(byte[]));

        read.Should().Throw<JsonException>();
    }

    [Fact]
    public void EachTypeAnActionTakes_IsProvedToCross()
    {
        var proved = Built.Concat(Sent).Select(row => (Type)row[0]).SelectMany(Parts).ToHashSet();

        ActionTypes.OfThePlatform.Except(proved).Should().BeEmpty("a type enters the list with the case that shows it crosses");
    }

    private static IEnumerable<Type> Parts(Type type) =>
        type.IsGenericType ? type.GetGenericArguments().SelectMany(Parts).Prepend(type.GetGenericTypeDefinition()) : [type];
}
