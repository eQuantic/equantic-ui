using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// Locks in the eQuantic.UI wire protocol for 64-bit integers: <see cref="long"/>/<see cref="ulong"/>
/// cross the wire as JSON <b>strings</b> so values beyond 2^53 survive into the client BigInt-backed
/// `long` runtime. Reads accept both strings (from the client) and bare numbers (lenient).
/// </summary>
public class EqJsonTests
{
    private sealed class Payload
    {
        public long Big { get; set; }
        public ulong UBig { get; set; }
        public int Small { get; set; }
        public decimal Price { get; set; }
    }

    private sealed class ConditionalPayload
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Text { get; set; } = "none";
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Count { get; set; } = 1;
        [JsonIgnore] public string Hidden { get; set; } = "a";
    }

    private sealed class TemporalPayload
    {
        public DateTime When { get; set; }
        public TimeSpan Duration { get; set; }
    }

    [Fact]
    public void Long_IsSerializedAsString()
    {
        var json = JsonSerializer.Serialize(new Payload { Big = long.MaxValue, UBig = ulong.MaxValue, Small = 42 }, EqJson.Options);

        json.Should().Contain("\"big\":\"9223372036854775807\"");
        json.Should().Contain("\"uBig\":\"18446744073709551615\"");
        // 32-bit stays a bare number — only 64-bit needs the string protocol.
        json.Should().Contain("\"small\":42");
    }

    /// <summary>
    /// A member an attribute leaves out by its value is written: the browser gives what arrived to an object its own
    /// constructor made, which kept the text the constructor gave where the server's held a null (#2922).
    /// </summary>
    [Fact]
    public void AMemberLeftOutByItsValue_IsWritten()
    {
        JsonSerializer.Serialize(new ConditionalPayload { Text = null, Count = 0 }, EqJson.Options).Should().Be("""{"text":null,"count":0}""");
        JsonSerializer.Serialize(new ConditionalPayload(), EqJson.Options).Should().Be("""{"text":"none","count":1}""");
    }

    [Fact]
    public void Long_StringValue_RoundTripsExactly()
    {
        const long original = 9007199254740993; // 2^53 + 1 — not representable as a double
        var json = JsonSerializer.Serialize(new Payload { Big = original }, EqJson.Options);
        var back = JsonSerializer.Deserialize<Payload>(json, EqJson.Options)!;

        back.Big.Should().Be(original);
    }

    [Fact]
    public void Long_AcceptsBareNumber_OnRead()
    {
        // Lenient read: a client (or hand-written caller) sending a plain number must still parse.
        var back = JsonSerializer.Deserialize<Payload>("{\"big\":42,\"uBig\":7,\"small\":1}", EqJson.Options)!;

        back.Big.Should().Be(42);
        back.UBig.Should().Be(7);
    }

    private sealed class Laid
    {
        public Space Gap { get; set; }
        public Space? Run { get; set; }
        public EdgeInsets Padding { get; set; }
    }

    /// <summary>A literal distance is the bare number its member was before it could be a step (#2468), and a step its rung
    /// and how many times over. Read back from either, and from the object the browser's twin is.</summary>
    [Fact]
    public void ADistance_IsANumberWhereItIsALiteral_AndItsStepWhereItIsOne()
    {
        var laid = new Laid
        {
            Gap = 12.5f,
            Padding = new EdgeInsets(new Space(SpaceStep.S4, 1), 8, 0, 2 * new Space(SpaceStep.S2, 1)),
        };

        var json = JsonSerializer.Serialize(laid, EqJson.Options);

        json.Should().Contain("\"gap\":12.5").And.Contain("\"start\":{\"step\":\"s4\",\"value\":1}").And.Contain("\"top\":8,\"end\":0")
            .And.Contain("\"bottom\":{\"step\":\"s2\",\"value\":2}");
        var back = JsonSerializer.Deserialize<Laid>(json, EqJson.Options)!;
        back.Gap.Should().Be(laid.Gap);
        back.Run.Should().BeNull();
        back.Padding.Should().Be(laid.Padding);
        JsonSerializer.Deserialize<Laid>("{\"gap\":{\"step\":\"none\",\"value\":12}}", EqJson.Options)!.Gap.Should().Be((Space)12);
        var refused = () => JsonSerializer.Deserialize<Laid>("{\"gap\":\"12px\"}", EqJson.Options);
        refused.Should().Throw<JsonException>();
    }

    /// <summary>What a browser sent wrong is refused as JSON that cannot be read, which a server action answers with a 400,
    /// never as a fault of the server.</summary>
    [Theory]
    [InlineData("{\"gap\":{\"step\":\"s4\",\"value\":\"2\"}}")]
    [InlineData("{\"gap\":{\"step\":\"s4\",\"value\":null}}")]
    [InlineData("{\"gap\":{\"step\":\"s7\",\"value\":2}}")]
    [InlineData("{\"gap\":[4]}")]
    public void ADistanceWrittenWrong_IsRefusedAsJson(string sent)
    {
        var read = () => JsonSerializer.Deserialize<Laid>(sent, EqJson.Options);

        read.Should().Throw<JsonException>();
    }

    [Fact]
    public void Options_UseCamelCase()
    {
        var json = JsonSerializer.Serialize(new Payload { Small = 1 }, EqJson.Options);
        json.Should().Contain("\"small\":");
        json.Should().NotContain("\"Small\":");
    }

    [Fact]
    public void Decimal_IsSerializedAsString_PreservingScale()
    {
        var json = JsonSerializer.Serialize(new Payload { Price = 100.50m }, EqJson.Options);

        // String form preserves the trailing zero (scale) — a JSON number would normalize to 100.5.
        json.Should().Contain("\"price\":\"100.50\"");
    }

    [Fact]
    public void Decimal_HighPrecision_RoundTripsExactly()
    {
        // 28 significant digits — far beyond what a double (the JS number type) can hold.
        const decimal original = 0.1234567890123456789012345678m;
        var json = JsonSerializer.Serialize(new Payload { Price = original }, EqJson.Options);
        var back = JsonSerializer.Deserialize<Payload>(json, EqJson.Options)!;

        back.Price.Should().Be(original);
    }

    [Fact]
    public void Decimal_AcceptsBareNumber_OnRead()
    {
        var back = JsonSerializer.Deserialize<Payload>("{\"price\":19.99}", EqJson.Options)!;
        back.Price.Should().Be(19.99m);
    }

    [Fact]
    public void DateTime_CrossesAsIso8601_AndRoundTrips()
    {
        // The client `dateTime` compat type parses/emits this ISO form (no custom converter needed —
        // System.Text.Json's default DateTime handling already matches).
        var payload = new TemporalPayload { When = new DateTime(2024, 1, 15, 9, 30, 0), Duration = TimeSpan.FromHours(25) };
        var json = JsonSerializer.Serialize(payload, EqJson.Options);

        json.Should().Contain("\"when\":\"2024-01-15T09:30:00\"");
        // TimeSpan uses the .NET "c" constant format — what the client TimeSpan compat type emits/parses.
        json.Should().Contain("\"duration\":\"1.01:00:00\"");

        var back = JsonSerializer.Deserialize<TemporalPayload>(json, EqJson.Options)!;
        back.When.Should().Be(payload.When);
        back.Duration.Should().Be(payload.Duration);
    }

    private enum Shelf { Core, DataAccess }

    [Flags]
    private enum Channels { None = 0, Colors = 1, Shadow = 2 }

    private sealed record Row(string Id, Shelf Shelf, Channels Channels);

    [Fact]
    public void Enums_CrossAsTheirCamelCaseMemberName_EvenNestedInAPayload()
    {
        // Transpiled code compares enums as camelCase member-name STRINGS; a JSON number would fail
        // every client-side comparison silently — and nested values (a record inside an array in the
        // SSR payload) are exactly where that bites.
        var json = System.Text.Json.JsonSerializer.Serialize(
            new[] { new Row("eQuantic.Data", Shelf.DataAccess, Channels.Colors | Channels.Shadow) },
            EqJson.Options);

        json.Should().Contain("\"shelf\":\"dataAccess\"");
        // [Flags] stays NUMERIC on both sides — a combination has no member name.
        json.Should().Contain("\"channels\":3");
    }

    [Fact]
    public void EnumReads_AcceptTheNameInEitherCasing_OrTheOrdinal()
    {
        var fromCamel = System.Text.Json.JsonSerializer.Deserialize<Row>(
            "{\"id\":\"a\",\"shelf\":\"dataAccess\",\"channels\":1}", EqJson.Options);
        var fromPascal = System.Text.Json.JsonSerializer.Deserialize<Row>(
            "{\"id\":\"a\",\"shelf\":\"DataAccess\",\"channels\":1}", EqJson.Options);
        var fromOrdinal = System.Text.Json.JsonSerializer.Deserialize<Row>(
            "{\"id\":\"a\",\"shelf\":1,\"channels\":1}", EqJson.Options);

        fromCamel!.Shelf.Should().Be(Shelf.DataAccess);
        fromPascal!.Shelf.Should().Be(Shelf.DataAccess);
        fromOrdinal!.Shelf.Should().Be(Shelf.DataAccess);
    }
    /// <summary>
    /// A dictionary keyed by an enum crosses both ways, each key written as the transpiled side holds
    /// it: a member's camelCase name, and a flags enum's number. EqJson refused the first both ways,
    /// and wrote the second by its names (#442). Both cross as their pairs (#437).
    /// </summary>
    [Fact]
    public void ADictionaryKeyedByAnEnum_CrossesBothWays_AsTheBrowserHoldsItsKeys()
    {
        var byShelf = new Dictionary<Shelf, int> { [Shelf.DataAccess] = 1, [Shelf.Core] = 2 };
        var byChannels = new Dictionary<Channels, int> { [Channels.Colors] = 1, [Channels.Colors | Channels.Shadow] = 3 };

        var shelfJson = JsonSerializer.Serialize(byShelf, EqJson.Options);
        var channelsJson = JsonSerializer.Serialize(byChannels, EqJson.Options);

        shelfJson.Should().Be("[[\"dataAccess\",1],[\"core\",2]]");
        channelsJson.Should().Be("[[1,1],[3,3]]");
        JsonSerializer.Deserialize<Dictionary<Shelf, int>>(shelfJson, EqJson.Options).Should().Equal(byShelf);
        JsonSerializer.Deserialize<Dictionary<Channels, int>>(channelsJson, EqJson.Options).Should().Equal(byChannels);
    }

    /// <summary>
    /// A name no member has is refused, as System.Text.Json's own enum converter refuses it: read as
    /// the default, a stale or forged value became the enum's first member, and two such keys of a
    /// dictionary collapsed into one, or failed on a duplicate key that named neither.
    /// </summary>
    [Fact]
    public void AnEnumTextNoMemberHas_IsRefused_AsAValueAndAsAKey()
    {
        var asValue = () => JsonSerializer.Deserialize<Shelf>("\"gone\"", EqJson.Options);
        var asKey = () => JsonSerializer.Deserialize<Dictionary<Shelf, int>>("[[\"gone\",1],[\"old\",2]]", EqJson.Options);
        var asFlagsKey = () => JsonSerializer.Deserialize<Dictionary<Channels, int>>("[[\"Nope\",1]]", EqJson.Options);

        asValue.Should().Throw<JsonException>().WithMessage("*'gone'*");
        asKey.Should().Throw<JsonException>().WithMessage("*'gone'*");
        asFlagsKey.Should().Throw<JsonException>().WithMessage("*'Nope'*");
        JsonSerializer.Deserialize<Shelf>("\"DataAccess\"", EqJson.Options).Should().Be(Shelf.DataAccess);
    }

    /// <summary>
    /// A closed vocabulary hierarchy carries the KIND it is as data (#1938), since the wire carries no type: the
    /// page's state is written by the value's runtime type, as <c>SerializeState</c> writes it, and the browser reads
    /// <c>gradientKind</c> and <c>brushKind</c> to rebuild the kind that was sent (the twin's <c>$kindOf</c>). The
    /// literal is the one <c>opacity-gradient-hydration.spec.ts</c> hydrates.
    /// </summary>
    [Fact]
    public void AMaskAndAPattern_CarryTheirKind_AsTheStateWritesThem()
    {
        object linear = new eQuantic.UI.Primitives.LinearOpacityGradient(90, [new(0, 1), new(0.5f, 0)]);
        object radial = new eQuantic.UI.Primitives.RadialOpacityGradient(new(0.5f, 0.5f),
            eQuantic.UI.Primitives.RadialExtent.ClosestSide, [new(0, 1), new(1, 0)]);
        object grid = new eQuantic.UI.Primitives.GridPattern(12, new eQuantic.UI.Primitives.ColorToken(
            eQuantic.UI.Primitives.Color.FromRgb(0x3E, 0x27, 0x23)));

        JsonSerializer.Serialize(linear, EqJson.Options).Should().Contain("\"gradientKind\":\"linear\"");
        JsonSerializer.Serialize(radial, EqJson.Options).Should().Contain("\"gradientKind\":\"radial\"")
            .And.Contain("\"extent\":{\"kind\":\"closestSide\"");
        JsonSerializer.Serialize(grid, EqJson.Options).Should().Contain("\"brushKind\":\"grid\"");
    }

    /// <summary>
    /// A fill is declared as a <c>Brush</c>, and crosses as the kind it holds (#2528): written as the base, a gradient
    /// arrived with no stop. A colour laid where every colour is crosses as the token alone, the bytes a fill wrote
    /// when it was a colour; one laid or clipped elsewhere says so beside it, and both read back.
    /// </summary>
    [Fact]
    public void AFill_CrossesAsTheKindItHolds_AndAColourAsItsToken()
    {
        var black = new eQuantic.UI.Primitives.ColorToken(eQuantic.UI.Primitives.Color.FromRgb(0x10, 0x14, 0x18));
        var grid = new eQuantic.UI.Primitives.GridPattern(12, black);
        foreach (var (fill, kind) in new (eQuantic.UI.Primitives.Brush Fill, string Kind)[]
                 {
                     (eQuantic.UI.Primitives.Brush.Linear(eQuantic.UI.Primitives.GradientDirection.ToBottom, black, black), "linear"),
                     (eQuantic.UI.Primitives.Brush.Radial(black, black), "radial"),
                     (grid, "grid"),
                     (new eQuantic.UI.Primitives.ImagePattern("img/linen.png", 120), "image"),
                     (eQuantic.UI.Primitives.Brush.Layered(black, grid), "layered"),
                 })
            JsonSerializer.Serialize(fill, EqJson.Options).Should().Contain($"\"brushKind\":\"{kind}\"", $"{kind}");

        var token = JsonSerializer.Serialize(black, EqJson.Options);
        JsonSerializer.Serialize<eQuantic.UI.Primitives.Brush>(black, EqJson.Options).Should().Be(token);
        JsonSerializer.Serialize(eQuantic.UI.Primitives.Brush.Layered(black), EqJson.Options)
            .Should().Contain($"\"layers\":[{token}]", "a colour among layers is its token too");

        var clipped = new eQuantic.UI.Primitives.SolidBrush(black) { ClipTo = eQuantic.UI.Primitives.BoxArea.Padding };
        var written = JsonSerializer.Serialize<eQuantic.UI.Primitives.Brush>(clipped, EqJson.Options);
        written.Should().Contain("\"brushKind\":\"solid\"").And.Contain("\"clipTo\":\"padding\"");
        JsonSerializer.Deserialize<eQuantic.UI.Primitives.SolidBrush>(written, EqJson.Options).Should().Be(clipped);
        JsonSerializer.Deserialize<eQuantic.UI.Primitives.SolidBrush>(token, EqJson.Options)
            .Should().Be(new eQuantic.UI.Primitives.SolidBrush(black));
    }

    private static readonly ColorToken Ink = new(Color.FromRgb(0x10, 0x14, 0x18));
    private static readonly ColorToken Paper = new(Color.FromRgb(0xF4, 0xF1, 0xEA));

    /// <summary>One fill of every kind, with what a kind builds through a factory: an angle, a line between two points, an
    /// ellipse in dp, a tile's side as a fraction, and layers whose areas differ.</summary>
    private static readonly Dictionary<string, Brush> Fills = new()
    {
        ["a colour"] = Ink,
        ["a clipped colour"] = new SolidBrush(Ink) { ClipTo = BoxArea.Padding },
        ["a gradient at an angle"] = Brush.Linear(GradientLine.Angle(30), Ink, new GradientStop(Paper, 0.4f)),
        ["a gradient between two points"] = Brush.Linear(GradientLine.Between(new Point(0, 0), new Point(1, 0.5f)), Ink, Paper),
        ["a radial gradient"] = Brush.Radial(new Point(0.2f, 0.8f), RadialExtent.Dp(40, 20), Ink, Paper) with { ClipTo = BoxArea.Content },
        ["a grid"] = new GridPattern(12, Ink, 2) { Area = BoxArea.Content },
        ["a drawing"] = new DrawingPattern(new VectorDrawing(0, 0, 8, 8, [new VectorShape("M0 0h8v8z", VectorPaint.Inherit)]),
            TileLength.Fraction(0.5f), tint: Paper) { Opacity = 0.5f, HorizontalRepeat = TileRepeat.Once },
        ["an image"] = new ImagePattern("img/linen.png", 120) { Anchor = new Point(1, 0), Offset = new Point(4, -4) },
        ["layers"] = Brush.Layered(Ink, new GridPattern(8, Paper), Brush.Linear(GradientDirection.ToTop, Ink, Paper)),
        ["layers clipped together"] = Brush.Layered(Ink, new GridPattern(8, Paper)) with { ClipTo = BoxArea.Padding },
    };

    public static IEnumerable<object[]> FillRows() => Fills.Keys.Select(name => new object[] { name });

    /// <summary>
    /// What a Server Action is handed reads back as it was written (#2528), every kind of fill in a style, through the
    /// options the endpoint reads arguments with. Compared as the wire writes both, so a member read as its default shows.
    /// </summary>
    [Theory]
    [MemberData(nameof(FillRows))]
    public void AFill_AServerActionIsHanded_ReadsBackAsItWasWritten(string name)
    {
        var written = JsonSerializer.Serialize(new BoxStyle { Background = Fills[name] }, EqJson.Options);

        var read = JsonSerializer.Deserialize<BoxStyle>(written, ServerActionsEndpoint.ArgumentOptions);

        JsonSerializer.Serialize(read, EqJson.Options).Should().Be(written);
    }

    [Fact]
    public void EveryKindOfFill_IsReadBackByARow()
    {
        Fills.Values.Select(fill => fill.GetType()).Should().Contain(
            typeof(Brush).Assembly.GetExportedTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(Brush))),
            "a kind with no row is one no test says the server can read");
    }

    /// <summary>What a fill derives is not data: its colours and a gradient's resolved stops stay off the wire.</summary>
    [Fact]
    public void WhatAFillDerives_IsNotWritten()
    {
        foreach (var (name, fill) in Fills)
            JsonSerializer.Serialize(fill, EqJson.Options).Should().NotContain("\"colors\"", name)
                .And.NotContain("\"resolved\"", name);
    }

    [Theory]
    [InlineData("""{"brushKind":"linear","line":{"kind":"angle","degrees":1e9},"stops":[{"color":{"light":{"r":0,"g":0,"b":0,"a":255}}}]}""")]
    [InlineData("""{"brushKind":"layered","layers":[]}""")]
    [InlineData("""{"brushKind":"grid","cell":0,"color":{"light":{"r":0,"g":0,"b":0,"a":255}}}""")]
    [InlineData("""{"brushKind":"image","source":"/tile.png"}""")]
    public void AFillItsTypeRefuses_IsAMalformedArgument(string json)
    {
        using var argument = JsonDocument.Parse(json);
        var read = () => ServerActionsEndpoint.ReadArgument(argument.RootElement, typeof(Brush));

        read.Should().Throw<JsonException>("the endpoint answers 400 for one, and 500 for anything else");
    }

    /// <summary>A number its type does not hold is what the caller sent, alone or in a collection: its parser throws an
    /// <c>OverflowException</c>, which was answered as the action's failure.</summary>
    [Theory]
    [InlineData("\"99999999999999999999\"", typeof(long))]
    [InlineData("\"-1\"", typeof(ulong))]
    [InlineData("\"79228162514264337593543950336\"", typeof(decimal))]
    [InlineData("[\"99999999999999999999\"]", typeof(Queue<long>))]
    public void ANumberOutOfRange_IsAMalformedArgument(string json, Type type)
    {
        using var argument = JsonDocument.Parse(json);
        var read = () => ServerActionsEndpoint.ReadArgument(argument.RootElement, type);

        read.Should().Throw<JsonException>("the endpoint answers 400 for one, and 500 for anything else");
    }

    /// <summary>
    /// A fill is declared by any base of its closed set, as a text's gradient is (#2528): each one reads the kinds that
    /// are its own and refuses the rest. Only the root was read, so a member declared a <c>Gradient</c> could be sent
    /// and never received.
    /// </summary>
    [Fact]
    public void EveryBaseOfTheClosedSet_ReadsItsOwnKinds_AndRefusesTheRest()
    {
        var bases = typeof(Brush).Assembly.GetExportedTypes()
            .Where(type => type.IsAbstract && typeof(Brush).IsAssignableFrom(type)).ToList();
        bases.Should().Contain(new[] { typeof(Brush), typeof(Gradient), typeof(Pattern), typeof(ArtworkPattern) });

        foreach (var declared in bases)
            foreach (var (name, fill) in Fills)
            {
                var argument = JsonSerializer.SerializeToElement<Brush>(fill, EqJson.Options);
                var read = () => ServerActionsEndpoint.ReadArgument(argument, declared);
                if (declared.IsInstanceOfType(fill))
                    JsonSerializer.Serialize((Brush)read()!, EqJson.Options).Should().Be(argument.GetRawText(), $"{name} as a {declared.Name}");
                else read.Should().Throw<JsonException>($"{name} is no {declared.Name}");
            }
    }

    public static IEnumerable<object[]> TokenShapeRows() => TokenShapes.Rows();

    /// <summary>
    /// A colour token crosses with the fewest legs that say it (#2480): its More pair when it differs from Standard at
    /// either level, its Medium pair when that is not its More pair. Each of the six shapes is read back equal.
    /// </summary>
    [Theory]
    [MemberData(nameof(TokenShapeRows))]
    public void AColorToken_CrossesWithTheFewestLegsThatSayIt_AndReadsBackEqual(TokenShapes.Shape shape)
    {
        var json = JsonSerializer.Serialize(shape.Token, EqJson.Options);

        using var document = JsonDocument.Parse(json);
        document.RootElement.EnumerateObject().Select(member => member.Name).Should().Equal(
            new[] { "light", "dark" }
                .Concat(shape.WritesMore ? ["moreLight", "moreDark"] : [])
                .Concat(shape.WritesMedium ? ["mediumLight", "mediumDark"] : []), shape.Name);
        JsonSerializer.Deserialize<ColorToken>(json, EqJson.Options).Should().Be(shape.Token, shape.Name);
    }

    /// <summary>A pair that arrives with one leg is read as the leg the token answers without it: the other level's,
    /// then the Standard one.</summary>
    [Fact]
    public void AColorTokenWhosePairLacksALeg_ReadsItAsTheLegItAnswersWithoutIt()
    {
        var a = Color.FromRgb(1, 2, 3);
        var b = Color.FromRgb(4, 5, 6);
        var c = Color.FromRgb(7, 8, 9);
        string Leg(Color color) => $"{{\"r\":{color.R},\"g\":{color.G},\"b\":{color.B},\"a\":{color.A}}}";

        var token = JsonSerializer.Deserialize<ColorToken>(
            $"{{\"light\":{Leg(a)},\"dark\":{Leg(b)},\"mediumDark\":{Leg(c)}}}", EqJson.Options);

        token.MediumLight.Should().Be(a);
        token.MediumDark.Should().Be(c);
        token.MoreLight.Should().Be(a, "More answers the Medium pair, whose light leg is the Standard one");
        token.MoreDark.Should().Be(c);
    }

    /// <summary>
    /// What a value of the SDK's works out from its own members is not on the wire: its twin works it out (#2891). A
    /// member it was built with stays, and so does the one that says which of a closed hierarchy's kinds it is.
    /// </summary>
    [Theory]
    [MemberData(nameof(ValuesThatWorkSomethingOut))]
    public void WhatAValueOfTheVocabularyWorksOut_IsNotWritten(object value, string[] written)
    {
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(value, value.GetType(), EqJson.Options));

        json.RootElement.EnumerateObject().Select(member => member.Name).Should().BeEquivalentTo(written);
    }

    public static TheoryData<object, string[]> ValuesThatWorkSomethingOut => new()
    {
        { VectorPaint.Solid(Color.Black), ["kind", "color", "gradient"] },
        { new VectorDrawing(0, 0, 8, 4, []), ["minX", "minY", "width", "height", "shapes"] },
        { new EdgeInsets(1, 2, 3, 4), ["start", "top", "end", "bottom"] },
        { new Rect(1, 2, 3, 4), ["x", "y", "width", "height"] },
        { new CornerRadii(1, 2, 3, 4), ["topLeft", "topRight", "bottomRight", "bottomLeft"] },
    };

    /// <summary>A type of the app's writes what System.Text.Json writes: a page may read a member eqc wrote as data.</summary>
    [Fact]
    public void WhatATypeOfTheAppsWorksOut_IsWritten() =>
        JsonSerializer.Serialize(new Line(2, 3), EqJson.Options).Should().Contain("\"total\":6");

    private sealed record Line(int Count, int Price)
    {
        public int Total => Count * Price;
    }
}
