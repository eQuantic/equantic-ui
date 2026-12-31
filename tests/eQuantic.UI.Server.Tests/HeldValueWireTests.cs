using System.Collections;
using System.Dynamic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using eQuantic.UI.Server.Json;
using eQuantic.UI.Server.Rendering;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What crosses of a value held as an <c>object</c>, or as an interface or a type parameter that says nothing of it: the value with its
/// type beside it (#3165). The mark is the server's alone, so what a visitor typed is always inside one, whatever its members are called.
/// </summary>
public sealed class HeldValueWireTests
{
    public enum Status { Open, InProgress }

    [Flags]
    public enum Rights { None = 0, Read = 1, Write = 2 }

    public sealed record Dog(string Name, long Legs);

    public sealed record Holding(object? Thing, IComparable? Order);

    public sealed record PageOf<T>(T Item, IReadOnlyList<T> Rest, int Total);

    public class Shelf<T>
    {
        public T? Top { get; set; }
        public string Name { get; set; } = "";
    }

    public sealed class DeepShelf<T> : Shelf<T>
    {
        public Dictionary<string, T> Under { get; set; } = [];
    }

    public interface IShelved<T>
    {
        T Top { get; }
    }

    public sealed class DogShelf : IShelved<Dog>
    {
        public Dog Top { get; init; } = new("Rex", 4);
    }

    /// <summary>A generic component's members, as its definition declares them.</summary>
    public sealed class Feed<T>
    {
        public T? One = default;
        public PageOf<T>? Page = null;
        public Shelf<T>? Shelf = null;
        public IShelved<T>? Shelved = null;
        public List<(string Name, PageOf<T> Page)> Pages = [];
        public PageOf<int>? Counted = null;
    }

    public sealed class Upper : JsonConverter<object>
    {
        public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => null;

        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options) => JsonSerializer.Serialize(writer, value, value.GetType());
    }

    public sealed record Converted([property: JsonConverter(typeof(Upper))] object Thing, object Other);

    /// <summary>A record whose member a converter given to the options in code writes, which this assembly adds as an app does.</summary>
    public sealed record ConvertedInCode(object? Thing);

#pragma warning disable CA2255 // The options take a resolver until their first use, as an app's Program.cs gives it.
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void ConvertInCode() => EqJson.Options.TypeInfoResolver =
        (EqJson.Options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver()).WithAddedModifier(type =>
        {
            if (type.Type == typeof(ConvertedInCode)) type.Properties.Single().CustomConverter = new Upper();
        });
#pragma warning restore CA2255

    private static readonly HeldNames Named = new(new[]
    {
        typeof(Dog), typeof(Status), typeof(Rights), typeof(List<long>), typeof(HashSet<string>), typeof(Dictionary<string, Dog>), typeof(PageOf<long>),
    }.Select(type => type.ToString()));

    private const string DogsName = "eQuantic.UI.Server.Tests.HeldValueWireTests+Dog";
    // As the encoder writes the `+` of a nested type.
    private const string DogsNameInJson = "eQuantic.UI.Server.Tests.HeldValueWireTests\\u002BDog";
    private const string Rex = $$$"""{"$held":"{{{DogsNameInJson}}}","value":{"name":"Rex","legs":"4"}}""";

    private static readonly Dog TheDog = new("Rex", 4);

    [Fact]
    public void AValueThatSaysWhatItIs_ArrivesBare()
    {
        Held("tea").Should().Be("\"tea\"");
        Held(true).Should().Be("true");
        Held(3).Should().Be("3");
        Held((byte)3).Should().Be("3");
        Held(0.5).Should().Be("0.5");
        Held(new Uri("https://equantic.tech/")).Should().Be("\"https://equantic.tech/\"");
        Held(new Version(1, 2)).Should().Be("\"1.2\"");
    }

    [Fact]
    public void ANumberADateACharAndAGuid_AreSaidByTheirNames()
    {
        Held(4L).Should().Be(Marked("System.Int64", "\"4\""));
        Held(4UL).Should().Be(Marked("System.UInt64", "\"4\""));
        Held(1.50m).Should().Be(Marked("System.Decimal", "\"1.50\""));
        Held(0.1f).Should().Be(Marked("System.Single", "0.1"));
        Held(float.NaN).Should().Be(Marked("System.Single", "\"NaN\""));
        Held(double.PositiveInfinity).Should().Be(Marked("System.Double", "\"Infinity\""));
        Held('a').Should().Be(Marked("System.Char", "\"a\""));
        Held(Guid.Empty).Should().Be(Marked("System.Guid", "\"00000000-0000-0000-0000-000000000000\""));
        Held(new DateOnly(2026, 12, 29)).Should().Be(Marked("System.DateOnly", "\"2026-12-29\""));
        Held(new TimeSpan(1, 2, 3)).Should().Be(Marked("System.TimeSpan", "\"01:02:03\""));
    }

    [Fact]
    public void AValueTheCodeNames_IsSaidByItsName()
    {
        Held(TheDog).Should().Be(Rex);
        Held(Status.InProgress).Should().Be(Marked(typeof(Status), "\"inProgress\""));
        Held(Rights.Read | Rights.Write).Should().Be(Marked(typeof(Rights), "3"));
        Held(new List<long> { 4 }).Should().Be(Marked(typeof(List<long>), "[\"4\"]"));
        Held(new HashSet<string> { "a" }).Should().Be(Marked(typeof(HashSet<string>), "[\"a\"]"));
        Held(new Dictionary<string, Dog> { ["a"] = TheDog }).Should().Be(Marked(typeof(Dictionary<string, Dog>), """[["a",{"name":"Rex","legs":"4"}]]"""));
    }

    [Fact]
    public void WhatHoldsValues_NeedsNoName_AndSaysEachOfThem()
    {
        Held((1, 2L)).Should().Be(Marked("()", $"[1,{Marked("System.Int64", "\"2\"")}]"));
        Held(KeyValuePair.Create("a", 'b')).Should().Be(Marked("(,)", $"[\"a\",{Marked("System.Char", "\"b\"")}]"));
        Held(new object?[] { 1, null, 'b' }).Should().Be(Marked("[]", $"[1,null,{Marked("System.Char", "\"b\"")}]", Text(typeof(object[]))));
        Held(new ArrayList { TheDog }).Should().Be(Marked("[]", $"[{Rex}]", Text(typeof(ArrayList))));
        Held(new { At = 1L, Who = TheDog }).Should().Be(Marked("{}", $$"""{"at":{{Marked("System.Int64", "\"1\"")}},"who":{{Rex}}}""", """["At","Who"]"""));
        IDictionary<string, object?> bag = new ExpandoObject();
        bag["Legs"] = 4L;
        Held(bag).Should().Be(Marked("{}", $$"""{"Legs":{{Marked("System.Int64", "\"4\"")}}}""", Text(typeof(ExpandoObject))));
    }

    [Fact]
    public void AMemberOfARecord_IsHeldAsTheMemberSays()
    {
        Declared(new Holding(TheDog, 4L)).Should().Be($$"""{"thing":{{Rex}},"order":{{Marked("System.Int64", "\"4\"")}}}""");
        Declared<IReadOnlyList<Holding>>([new(null, "a")]).Should().Be("""[{"thing":null,"order":"a"}]""");
    }

    /// <summary>What a visitor typed may be called as the mark is, at any depth: it is the value inside one.</summary>
    [Fact]
    public void AMarkInWhatAVisitorTyped_IsData()
    {
        const string typed = """{"$held":"System.Int64","value":"4","in":[{"$held":"","value":1}]}""";
        using var document = JsonDocument.Parse(typed);

        Held(document.RootElement).Should().Be(Marked("", typed));
        Held(JsonNode.Parse(typed)!).Should().Be(Marked("{:}", typed));
        Held(new object[] { document.RootElement }).Should().Be(Marked("[]", $"[{Marked("", typed)}]", Text(typeof(object[]))));
        Declared(new Holding(document.RootElement, null)).Should().Be($$"""{"thing":{{Marked("", typed)}},"order":null}""");
        Declared(new Dictionary<string, object> { ["$held"] = "System.Int64", ["value"] = document.RootElement })
            .Should().Be($$"""[["$held","System.Int64"],["value",{{Marked("", typed)}}]]""");
        IDictionary<string, object?> bag = new ExpandoObject();
        bag["$held"] = "System.Int64";
        bag["value"] = "4";
        Held(bag).Should().Be(Marked("{}", """{"$held":"System.Int64","value":"4"}""", Text(typeof(ExpandoObject))), "the browser reads a mark once, and each member inside it as a value");
    }

    [Fact]
    public void ATypeThePageDoesNotName_IsRefused_AndItsNameStaysOnTheServer()
    {
        var written = () => Held(TheDog, HeldNames.None);
        written.Should().Throw<InvalidOperationException>().WithMessage($"A {DogsName} is held as an object, and no code of the page names that type*");

        foreach (var value in new object[] { Status.Open, new object[] { 1, Status.Open }, (1, Status.Open), new { Status.Open }, new Dictionary<string, object> { ["a"] = Status.Open }, new MemoryStream(), 1.0.GetType() })
            ((Action)(() => Held(value, HeldNames.None))).Should().Throw<InvalidOperationException>(value.GetType().Name);

        // A list of numbers needs no name: each of them says what it is.
        Held(new List<int> { 4 }, HeldNames.None).Should().Be(Marked("[]", "[4]", Text(typeof(List<int>))));
        // One of a type of the app's crosses with no name while it holds none, and says nothing of that type.
        Held(new List<Dog>(), HeldNames.None).Should().Be(Marked("[]", "[]"));
    }

    [Fact]
    public void AValueThatHoldsItself_IsRefused()
    {
        var held = new List<object>();
        held.Add(held);

        ((Action)(() => Held(held))).Should().Throw<InvalidOperationException>().WithMessage("*levels deep, or holds itself.");
    }

    /// <summary>One class of the browser's stands for every closing of a generic component, whose map says a <c>T</c> is a held value.</summary>
    [Fact]
    public void WhatAGenericComponentHolds_IsSaidWhereverItsDefinitionSaysT()
    {
        var page = new PageOf<Dog>(TheDog, [TheDog], 2);
        var written = $$"""{"item":{{Rex}},"rest":[{{Rex}}],"total":2}""";

        Erased("One", TheDog).Should().Be(Rex);
        Erased("Page", page).Should().Be(written);
        Erased("Pages", new List<(string, PageOf<Dog>)> { ("a", page) }).Should().Be($"[[\"a\",{written}]]");
        Erased("Shelf", new Shelf<Dog> { Top = TheDog, Name = "s" }).Should().Be($$"""{"top":{{Rex}},"name":"s"}""");
        Erased("Shelf", new DeepShelf<Dog> { Top = TheDog, Under = { ["a"] = TheDog } }).Should()
            .Be($$"""{"under":[["a",{{Rex}}]],"top":{{Rex}},"name":""}""", "a class below the one it says shows what it adds as its own definition says");
        Erased("Shelved", new DogShelf()).Should().Be($$"""{"top":{{Rex}}}""", "the interface says it is a T, whatever the class says");
    }

    [Fact]
    public void AnActionsAnswer_IsWrittenAsItsDefinitionSays()
    {
        Answer(new PageOf<long>(4, [], 1), typeof(Feed<>).GetField("Page")!.FieldType)
            .Should().Be($$"""{"item":{{Marked("System.Int64", "\"4\"")}},"rest":[],"total":1}""");
        Answer(new PageOf<long>(4, [], 1), open: null).Should().Be("""{"item":"4","rest":[],"total":1}""");
        Answer(new Holding(TheDog, null), open: null).Should().Be($$"""{"thing":{{Rex}},"order":null}""");
    }

    [Fact]
    public void AReadOfAServerValue_IsHeldAsItsMemberSays()
    {
        var shelf = new Shelf<Dog> { Top = TheDog, Name = "s" };
        var wire = TwinWire.Of(null);

        var projected = HydrationProjection.Of(shelf, "Top,Name", typeof(Shelf<Dog>), typeof(Feed<>).GetField("Shelf")!.FieldType,
            (value, declared, open) => wire.Read(declared, value, Named, open));

        JsonSerializer.Serialize(projected, EqJson.Options).Should().Be($$"""{"Top":{{Rex}},"Name":"s"}""".Replace("\"Top\"", "\"top\"").Replace("\"Name\"", "\"name\""));
    }

    /// <summary>What a converter of the app's writes is data. A <c>[JsonConverter]</c> says so to the build too; one given in code does not.</summary>
    [Fact]
    public void WhatAConverterOfTheAppsWrites_IsDataWhereTheBuildSeesIt()
    {
        Declared(new Converted(new { a = 1 }, 4L)).Should().Be($$"""{"thing":{"a":1},"other":{{Marked("System.Int64", "\"4\"")}}}""");

        ((Action)(() => Declared(new ConvertedInCode("a")))).Should().Throw<InvalidOperationException>()
            .WithMessage("*ConvertedInCode.Thing*Put a [JsonConverter] on the member.");
        Declared(new ConvertedInCode(null)).Should().Be("""{"thing":null}""");
    }

    private static string Marked(string name, string value, string? text = null) =>
        $$"""{"$held":"{{name}}","value":{{value}}{{(text is null ? "" : $",\"text\":{text}")}}}""";

    private static string Marked(Type type, string value) => Marked(Text(type).Trim('"'), value);

    private static string Text(Type type) => $"\"{JsonEncodedText.Encode(type.ToString(), EqJson.Options.Encoder)}\"";

    /// <summary>What a page's state writes of a member declared <c>object</c>.</summary>
    private static string Held(object value, HeldNames? names = null) => Written(typeof(object), value, names ?? Named, open: null);

    private static string Erased(string member, object value) =>
        Written(typeof(Feed<Dog>).GetField(member)!.FieldType, value, Named, typeof(Feed<>).GetField(member)!.FieldType);

    private static string Written(Type declared, object value, HeldNames names, Type? open) =>
        JsonSerializer.Serialize(TwinWire.Of(null).Held(declared, value, names, open), EqJson.Options);

    private static string Declared<T>(T value) => JsonSerializer.Serialize(value, TwinWire.Of(null).For(typeof(T), Named));

    private static string Answer<T>(T value, Type? open) where T : notnull
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = EqJson.Options.Encoder }))
            TwinWire.Of(null).Answer(writer, value, typeof(T), Named, open);
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }
}
