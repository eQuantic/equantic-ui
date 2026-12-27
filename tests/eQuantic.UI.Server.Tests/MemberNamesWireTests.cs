using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A member crosses under the name its twin reads it by, whatever the member is called and whatever <c>System.Text.Json</c>
/// calls it in JSON of the app's own (#2988). <c>ID</c> crossed as <c>id</c> and a member named by <c>[JsonPropertyName]</c>
/// under that name, and the browser read <c>undefined</c> in each.
/// </summary>
public class MemberNamesWireTests
{
    private sealed record Product(long ID, string SKU, decimal URLPrice, int X, string iPhone, [property: JsonPropertyName("sku_code")] string Code);

    private sealed class Part
    {
        [JsonPropertyName("sku_code")] public string Sku { get; set; } = "";
        [JsonInclude, JsonPropertyName("q")] public int QTY;
    }

    private sealed record Open<T>(int Qty) where T : class
    {
        [JsonExtensionData] public T? More { get; init; }
    }

    private abstract class Shape
    {
        [JsonPropertyName("display_name")] public virtual string Name { get; set; } = "";
        [JsonPropertyName("base_id"), JsonPropertyOrder(-1)] public int Id { get; set; } = 1;
        [JsonPropertyName("base_size")] public int Size { get; set; } = 2;
        public int Depth { get; set; } = 5;
    }

    private sealed class Circle : Shape
    {
        public override string Name { get; set; } = "";
        public new long Id { get; set; } = 3;
        [JsonIgnore] public new long Size { get; set; } = 4;
        [JsonIgnore] public new long Depth { get; set; } = 6;
    }

    private abstract record Holder
    {
        [JsonPropertyName("base_size")] public int Size { get; init; } = 2;
    }

    private sealed record Kept(long Size) : Holder
    {
        [JsonIgnore] public new long Size { get; init; } = Size;
    }

    private interface INamed
    {
        [JsonPropertyName("display_name")] string Name { get; }
    }

    private interface IBadge : INamed
    {
        new string Name { get; }
    }

    private sealed class Badge : IBadge
    {
        public string Name => "badge";
    }

    private interface ITitled
    {
        [JsonPropertyName("title")] string Name { get; }
    }

    private interface IBoth : INamed, ITitled;

    private sealed class Both : IBoth
    {
        public string Name => "both";
    }

    private sealed class Apart
    {
        public int Id { get; set; }
        [JsonPropertyName("legacy_id")] public int ID { get; set; }
    }

    private class Row
    {
        public string Item { get; set; } = "a";
    }

    private sealed class Grid : Row
    {
        public int this[int index] => index;
    }

    private static string Write<T>(T value) => JsonSerializer.Serialize(value, EqJson.Options);

    private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, EqJson.Options)!;

    [Fact]
    public void AMember_IsWrittenUnderItsTwinsName()
    {
        Write(new Product(1, "a", 2.5m, 3, "b", "c")).Should().Be(
            """{"iD":"1","sKU":"a","uRLPrice":"2.5","x":3,"iPhone":"b","code":"c"}""");
        Write(new Part { Sku = "a", QTY = 2 }).Should().Be("""{"sku":"a","qTY":2}""");
        Write(new { ID = 1, URL = "a" }).Should().Be("""{"iD":1,"uRL":"a"}""");
    }

    [Fact]
    public void AMember_IsReadUnderItsTwinsName()
    {
        var product = new Product(9007199254740993, "a", 2.5m, 3, "b", "c");
        Read<Product>(Write(product)).Should().Be(product);

        var part = Read<Part>("""{"sku":"a","qTY":2}""");
        (part.Sku, part.QTY).Should().Be(("a", 2));
    }

    /// <summary>A member and the one of its base it overrides or hides are one of the twin's, and .NET has both where they
    /// have two names in JSON. Where a <c>[JsonIgnore]</c> keeps the one that hides off the wire, .NET writes the base's under
    /// the name, whose value the twin would take for the member's own.</summary>
    [Fact]
    public void AMemberThatOverridesOrHidesOne_CrossesAsTheValuesOwn()
    {
        Write(new Circle { Name = "c" }).Should().Be("""{"name":"c","id":"3"}""");

        var circle = Read<Circle>("""{"name":"d","id":"5","size":6}""");
        (circle.Name, circle.Id, ((Shape)circle).Id, circle.Size, ((Shape)circle).Size).Should().Be(("d", 5L, 1, 4L, 2));
        Read<Kept>(Write(new Kept(7))).Should().Be(new Kept(0), "the parameter still has a member of its own to match");
    }

    /// <summary>An indexer hides nothing JSON carries, though reflection calls it a property named <c>Item</c>.</summary>
    [Fact]
    public void AMemberCalledItem_CrossesBesideAnIndexer()
    {
        Write(new Grid { Item = "b" }).Should().Be("""{"item":"b"}""");
        Read<Grid>("""{"item":"c"}""").Item.Should().Be("c");
    }

    /// <summary>An interface that declares again what a base of it has writes one, and so does one with two bases that each do.</summary>
    [Fact]
    public void AnInterfacesMember_CrossesOnce()
    {
        Write<IBadge>(new Badge()).Should().Be("""{"name":"badge"}""");
        Write<IBoth>(new Both()).Should().Be("""{"name":"both"}""");
    }

    /// <summary>Two members only a case apart are two of the twin's.</summary>
    [Fact]
    public void MembersOnlyACaseApart_BothCross()
    {
        Write(new Apart { Id = 1, ID = 2 }).Should().Be("""{"id":1,"iD":2}""");

        var apart = Read<Apart>("""{"id":1,"iD":2}""");
        (apart.Id, apart.ID).Should().Be((1, 2));
    }

    /// <summary>JSON of the app's own is written as it says, with the SDK's converters among its options too.</summary>
    [Fact]
    public void JsonOfTheAppsOwn_KeepsItsNames()
    {
        var part = new Part { Sku = "a", QTY = 2 };

        JsonSerializer.Serialize(part).Should().Be("""{"sku_code":"a","q":2}""");
        JsonSerializer.Serialize(part, EqJson.Create(JsonNamingPolicy.CamelCase)).Should().Be("""{"sku_code":"a","q":2}""");
    }

    /// <summary>What <c>[JsonExtensionData]</c> marks crosses as a member of its own, whole: null, empty or filled, and with
    /// an entry of another member's name (#2990). The wire wrote <c>{"qty":2,[["x",1]]}</c>, which is not JSON.</summary>
    [Fact]
    public void ExtensionData_CrossesAsAMemberOfItsOwn()
    {
        static JsonElement One() => JsonDocument.Parse("1").RootElement;

        Write(new Open<Dictionary<string, JsonElement>>(2)).Should().Be("""{"qty":2,"more":null}""");
        Write(new Open<Dictionary<string, JsonElement>>(2) { More = [] }).Should().Be("""{"qty":2,"more":[]}""");
        Write(new Open<Dictionary<string, JsonElement>>(2) { More = new() { ["x"] = One(), ["qty"] = One() } }).Should().Be("""{"qty":2,"more":[["x",1],["qty",1]]}""");
        Write(new Open<IDictionary<string, object>>(2)).Should().Be("""{"qty":2,"more":null}""");
        Write(new Open<IDictionary<string, object>>(2) { More = new Dictionary<string, object>() }).Should().Be("""{"qty":2,"more":[]}""");
        Write(new Open<IDictionary<string, object>>(2) { More = new Dictionary<string, object> { ["x"] = 1 } }).Should().Be("""{"qty":2,"more":[["x",1]]}""");
        Write(new Open<JsonObject>(2)).Should().Be("""{"qty":2,"more":null}""");
        Write(new Open<JsonObject>(2) { More = [] }).Should().Be("""{"qty":2,"more":{}}""");
        Write(new Open<JsonObject>(2) { More = new() { ["x"] = 1 } }).Should().Be("""{"qty":2,"more":{"x":1}}""");
    }

    [Fact]
    public void ExtensionData_IsReadFromItsMember()
    {
        var elements = Read<Open<Dictionary<string, JsonElement>>>("""{"qty":2,"more":[["x",1],["qty",3]]}""");
        elements.Qty.Should().Be(2);
        elements.More!.Select(entry => (entry.Key, entry.Value.GetInt32())).Should().Equal(("x", 1), ("qty", 3));
        Read<Open<Dictionary<string, JsonElement>>>("""{"qty":2,"more":null}""").More.Should().BeNull();
        Read<Open<Dictionary<string, JsonElement>>>("""{"qty":2,"more":[]}""").More.Should().BeEmpty();
        Read<Open<IDictionary<string, object>>>("""{"qty":2,"more":[["x",1]]}""").More!["x"].ToString().Should().Be("1");
        Read<Open<JsonObject>>("""{"qty":2,"more":{"x":1}}""").More!["x"]!.GetValue<int>().Should().Be(1);
    }

    /// <summary>In options of the app's own its entries are members of the value, as .NET writes them, and so they read back. What
    /// .NET does with a <c>JsonObject</c> there is .NET's.</summary>
    [Fact]
    public void ExtensionDataInJsonOfTheAppsOwn_IsWrittenAsMembers()
    {
        var options = EqJson.Create(JsonNamingPolicy.CamelCase);
        var open = new Open<Dictionary<string, JsonElement>>(2) { More = new() { ["x"] = JsonDocument.Parse("1").RootElement } };

        JsonSerializer.Serialize(open, options).Should().Be("""{"qty":2,"x":1}""");
        JsonSerializer.Serialize(open with { More = [] }, options).Should().Be("""{"qty":2}""");
        JsonSerializer.Serialize(new Open<IDictionary<string, object>>(2) { More = new Dictionary<string, object> { ["x"] = 1L } }, options)
            .Should().Be("""{"qty":2,"x":"1"}""", "a value is written by the converter that writes its type everywhere else");
        JsonSerializer.Deserialize<Open<Dictionary<string, JsonElement>>>("""{"qty":2,"x":1}""", options)!.More!["x"].GetInt32().Should().Be(1);
        JsonSerializer.Serialize(new Open<JsonObject>(2) { More = new() { ["x"] = 1 } }, options)
            .Should().Be(JsonSerializer.Serialize(new Open<JsonObject>(2) { More = new() { ["x"] = 1 } }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
