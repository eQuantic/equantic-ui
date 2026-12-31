using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using eQuantic.UI.Server.Json;
using Microsoft.Extensions.FileProviders;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What crosses of a value the browser rebuilds on its twin (#2357): every member the value was given, and none the twin
/// computes. The position decides. The same row crosses whole wherever the browser reads the JSON it arrived as.
/// </summary>
public sealed class TwinWireTests : IDisposable
{
    public sealed record Row(int Qty, int Price)
    {
        public int Total => Qty * Price;
    }

    public readonly record struct Cell(int At)
    {
        public bool First => At == 0;
    }

    /// <summary>A twin that derives nothing, which the list holds for what is inside it.</summary>
    public sealed record Order(string Name, IReadOnlyList<Row> Rows);

    public sealed class PlainBox
    {
        public Row? Row { get; set; }
    }

    /// <summary>One member of each kind a row can be held in, whole and rebuilt.</summary>
    public sealed record Holder
    {
        public Row? Itself { get; init; }
        public Cell? Maybe { get; init; }
        public Row[] Array { get; init; } = [];
        public HashSet<Row> Set { get; init; } = [];
        public Dictionary<Row, List<Row>> Keyed { get; init; } = [];
        public object? Anything { get; init; }
        public PlainBox? Plain { get; init; }
        public KeyValuePair<string, Row> Pair { get; init; }
        public (int At, Row Row) Placed { get; init; }
        public (Row Row, object Thing) Loose { get; init; }
        public IReadOnlyList<object> Things { get; init; } = [];
        public Dictionary<string, object> Named { get; init; } = [];
        public Row[,]? Table { get; init; }
        [JsonInclude] internal Row? Inside { get; init; }
        [JsonPropertyName("other")] public Row? Renamed { get; init; }
        [JsonPropertyName("sum")] public int Computed => 7;
    }

    public record Shape(string Name)
    {
        public string Label => Name + "!";
    }

    public sealed record Circle(double Radius) : Shape("circle")
    {
        public double Area => Radius * 2;
    }

    public sealed record Boxed<T>(T Value)
    {
        public string Kind => "box";
    }

    public sealed record Led<T>(T Value, (Led<T>? First, int At) Next);

    public sealed record Chain<T>(T Value, Chain<T>? Next)
    {
        public bool Last => Next is null;
    }

    [JsonDerivedType(typeof(Cat), "cat")]
    public record Animal(string Name)
    {
        public int Length => Name.Length;
    }

    public sealed record Cat(string Name) : Animal(Name);

    public sealed record Open(int Qty)
    {
        public int Twice => Qty * 2;
        [JsonExtensionData] public Dictionary<string, JsonElement>? More { get; init; }
    }

    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public sealed record Written(int Qty)
    {
        public int Twice => Qty * 2;
    }

    /// <summary>A record the browser holds as the array of what it enumerates.</summary>
    public sealed record Basket(string Name) : IEnumerable<Row>
    {
        public int Count => 1;
        public IEnumerator<Row> GetEnumerator() => new List<Row> { new(2, 3) }.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>A record no list names: another build's, or a type of a package.</summary>
    public sealed record Unlisted(int Qty)
    {
        public int Twice => Qty * 2;
    }

    /// <summary>A record whose notes the app keeps from the wire with a modifier of its own, which this assembly adds as an
    /// app does, before anything is written.</summary>
    public sealed record Customer(string Name, string Notes)
    {
        public int Length => Name.Length;
    }

#pragma warning disable CA2255 // The options take a resolver until their first use, as an app's Program.cs gives it.
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void KeepTheNotes() => EqJson.Options.TypeInfoResolver =
        (EqJson.Options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver()).WithAddedModifier(type =>
        {
            if (type.Type == typeof(Customer)) type.Properties.Remove(type.Properties.Single(property => property.Name == "notes"));
        });
#pragma warning restore CA2255

    private static readonly Dictionary<Type, string[]> Twins = new()
    {
        [typeof(Customer)] = ["Length"],
        [typeof(Row)] = ["Total"],
        [typeof(Cell)] = ["First"],
        [typeof(Order)] = [],
        [typeof(Holder)] = ["Computed"],
        [typeof(Shape)] = ["Label"],
        [typeof(Circle)] = ["Area", "Label"],
        [typeof(Boxed<>)] = ["Kind"],
        [typeof(Chain<>)] = ["Last"],
        [typeof(Led<>)] = [],
        [typeof(Animal)] = ["Length"],
        [typeof(Cat)] = ["Length"],
        [typeof(Open)] = ["Twice"],
        [typeof(Written)] = ["Twice"],
        [typeof(Basket)] = ["Count"],
    };

    private const string Lean = """{"qty":2,"price":3}""";
    private const string Full = """{"qty":2,"price":3,"total":6}""";

    /// <summary>The row where nothing says it is one, by the name the component's code has of it.</summary>
    private static readonly string Marked = $$"""{"$held":"{{JsonEncodedText.Encode(typeof(Row).ToString())}}","value":{{Lean}}}""";

    private static readonly HeldNames Rows = new([typeof(Row).ToString()]);

    private static readonly Row One = new(2, 3);

    private readonly string _webRoot = Directory.CreateTempSubdirectory("eq-twin-wire-").FullName;
    private readonly PhysicalFileProvider _files;

    public TwinWireTests() => _files = new PhysicalFileProvider(_webRoot);

    public void Dispose()
    {
        _files.Dispose();
        Directory.Delete(_webRoot, recursive: true);
    }

    [Fact]
    public void ARowCrosses_WithoutTheTotalItsTwinComputes() => Declared(One).Should().Be(Lean);

    [Fact]
    public void WhatHoldsARow_IsRebuilt_AndSoIsTheRow()
    {
        Declared(new Order("first", [One])).Should().Be($$"""{"name":"first","rows":[{{Lean}}]}""",
            "a twin that derives nothing is still one the browser rebuilds, and its rows are rebuilt inside it");
        Declared<IReadOnlyList<Row>>([One]).Should().Be($"[{Lean}]");
        Declared<IEnumerable<Row>>(new[] { One }.Where(_ => true)).Should().Be($"[{Lean}]");
        Declared<Row?[]>([One, null]).Should().Be($"[{Lean},null]");
        Declared<Queue<Row>>(new([One])).Should().Be($"[{Lean}]");
        Declared<IReadOnlyDictionary<string, Row>>(new Dictionary<string, Row> { ["a"] = One }).Should().Be($"""[["a",{Lean}]]""");
        Declared<Cell?>(new Cell(0)).Should().Be("""{"at":0}""");
        Declared(new Boxed<Row>(One)).Should().Be($$"""{"value":{{Lean}}}""");
        Declared(new Boxed<Boxed<Row>>(new(One))).Should().Be($$$"""{"value":{"value":{{{Lean}}}}}""");
    }

    [Fact]
    public void AMember_CrossesAsItsPositionIsReadInTheBrowser()
    {
        var holder = new Holder
        {
            Itself = One, Maybe = new Cell(0), Array = [One], Set = [One], Keyed = new() { [One] = [One] }, Anything = One, Plain = new() { Row = One },
            Pair = new("a", One), Placed = (1, One), Loose = (One, One), Things = [One], Named = new() { ["a"] = One }, Inside = One, Renamed = One,
        };

        using var written = JsonDocument.Parse(Declared(holder));

        string Of(string member) => written.RootElement.GetProperty(member).GetRawText();
        Of("itself").Should().Be(Lean);
        Of("maybe").Should().Be("""{"at":0}""");
        Of("array").Should().Be($"[{Lean}]");
        Of("set").Should().Be($"[{Lean}]");
        Of("keyed").Should().Be($"[[{Lean},[{Lean}]]]");
        Of("anything").Should().Be(Marked, "the type of what an object holds is said beside it, and its twin computes the total");
        Of("plain").Should().Be($$"""{"row":{{Full}}}""", "a class's value is a plain object there, and what it holds with it");
        Of("pair").Should().Be($"""["a",{Lean}]""");
        Of("placed").Should().Be($"[1,{Lean}]");
        Of("loose").Should().Be($"[{Full},{Marked}]", "one item nothing says the type of has the whole tuple written whole, as a dictionary's value has");
        Of("things").Should().Be($"[{Marked}]");
        Of("named").Should().Be($"""[["a",{Marked}]]""");
        Of("inside").Should().Be(Full, "eqc describes no member the serializer only writes because it is told to");
        Of("renamed").Should().Be(Lean, "a name for JSON of the app's own is no name on the wire, so the browser finds the member by its own");
        written.RootElement.EnumerateObject().Select(member => member.Name).Should().NotContain(["other", "sum", "computed"], "the twin computes it, whatever JSON calls it");
        Of("table").Should().Be("null");
    }

    [Fact]
    public void AValueThatIsNotWhatItsFieldDeclares_CrossesWhole()
    {
        Held(typeof(Shape), new Shape("square")).Should().Be("""{"name":"square"}""");
        Held(typeof(Shape), new Circle(2)).Should().Be("""{"radius":2,"area":4,"name":"circle","label":"circle!"}""",
            "the browser builds it on the shape's twin, which computes nothing of the circle's");
        Held(typeof(IEnumerable<Shape>), new List<Circle> { new(2) }).Should()
            .Be("""[{"radius":2,"area":4,"name":"circle","label":"circle!"}]""");
        Held(typeof(Circle), new Circle(2)).Should().Be("""{"radius":2,"name":"circle"}""");
        Held(typeof(IReadOnlyList<Row>), new List<Row> { One }).Should().Be($"[{Lean}]", "whatever class holds the rows");
        Held(typeof(IReadOnlyDictionary<string, Row>), new Dictionary<string, Row> { ["a"] = One }).Should().Be($"""[["a",{Lean}]]""");
        Held(typeof(Cell?), new Cell(0)).Should().Be("""{"at":0}""");
        Held(typeof(object), One).Should().Be(Marked);
        Held(typeof(PlainBox), new PlainBox { Row = One }).Should().Be($$"""{"row":{{Full}}}""");
    }

    [Fact]
    public void AValueWrittenAnotherWay_CrossesAsItDid()
    {
        Declared<Animal>(new Cat("tom")).Should().Be("""{"$type":"cat","name":"tom","length":3}""", "it is written by the type it is at run time");
        Declared(new Written(2)).Should().Be("""{"qty":"2","twice":"4"}""");
        Declared(new Basket("b")).Should().Be($"[{Lean}]", "a record that enumerates is the array of its rows, and those are rebuilt");
        Declared(new Unlisted(2)).Should().Be("""{"qty":2,"twice":4}""");
    }

    [Fact]
    public void AValueWithExtensionData_IsRebuiltLikeAnyOther()
    {
        using var one = JsonDocument.Parse("1");

        Declared(new Open(2) { More = new() { ["twice"] = one.RootElement } }).Should().Be("""{"qty":2,"more":[["twice",1]]}""");
        Declared(new Open(2)).Should().Be("""{"qty":2,"more":null}""");
    }

    [Fact]
    public void WhatTheAppKeepsFromTheWire_IsKeptFromThisOneToo()
    {
        JsonSerializer.Serialize(new Customer("ann", "private"), EqJson.Options).Should().Be("""{"name":"ann","length":3}""");
        Declared(new Customer("ann", "private")).Should().Be("""{"name":"ann"}""");
    }

    [Fact]
    public void AGenericThatHoldsItself_CrossesWhole()
    {
        // eqc describes the outer one by its members, T among them, and the inner one by its twin alone, whose own map says
        // nothing of a T: the browser reads the inner one's row as the JSON it arrived as.
        Declared(new Chain<Row>(One, new(One, null))).Should().Be(
            $$"""{"value":{{Full}},"next":{"value":{{Full}},"next":null,"last":true},"last":false}""");
        Declared(new Boxed<Chain<Row>>(new(One, null))).Should().Be(
            $$"""{"value":{"value":{{Full}},"next":null,"last":true},"kind":"box"}""");
        // Through a tuple too. One that may be null is a type the serializer itself throws on (IndexOutOfRangeException).
        Declared(new Led<Row>(One, (new(One, default), 1))).Should().Be(
            $$"""{"value":{{Full}},"next":[{"value":{{Full}},"next":[null,0]},1]}""");
    }

    [Fact]
    public void AServerWithNoList_WritesEveryMember_AndReadsTheListOnceItIsThere()
    {
        string Now() => JsonSerializer.Serialize(One, TwinWire.Of(_files).For(typeof(Row)));

        Now().Should().Be(Full);
        JsonSerializer.Serialize(One, TwinWire.Of(null).For(typeof(Row))).Should().Be(Full);

        DerivedMembersFile.Write(_webRoot, Twins);
        Now().Should().Be(Lean);

        // A save that turns the total into a member the row is given: its twin stores it, and it crosses again.
        DerivedMembersFile.Write(_webRoot, new Dictionary<Type, string[]> { [typeof(Row)] = [] });
        Now().Should().Be(Full);
    }

    [Fact]
    public void AListReadHalfway_WritesEveryMember()
    {
        DerivedMembersFile.Write(_webRoot, Twins);
        var path = Path.Combine(_webRoot, "_equantic", "derived-members.json");
        File.WriteAllText(path, File.ReadAllText(path)[..40]);

        JsonSerializer.Serialize(One, TwinWire.Of(_files).For(typeof(Row))).Should().Be(Full);
    }

    /// <summary>What an action answers and a topic publishes: a value written by the type it is declared.</summary>
    private string Declared<T>(T value)
    {
        DerivedMembersFile.Write(_webRoot, Twins);
        return JsonSerializer.Serialize(value, TwinWire.Of(_files).For(typeof(T), Rows));
    }

    /// <summary>What a page's state writes of a member declared <paramref name="declared"/>.</summary>
    private string Held(Type declared, object value)
    {
        DerivedMembersFile.Write(_webRoot, Twins);
        return JsonSerializer.Serialize(TwinWire.Of(_files).Held(declared, value, Rows), EqJson.Options);
    }
}
