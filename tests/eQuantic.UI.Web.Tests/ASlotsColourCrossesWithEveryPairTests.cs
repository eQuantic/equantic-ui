using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A colour a theme states in a component's slot crosses to the browser with every pair it steps up to (#2703). The
/// browser read a slot's colour by its first two legs, so a control drew its Standard colour at more contrast from the
/// first time the page drew it again.
/// </summary>
public class ASlotsColourCrossesWithEveryPairTests
{
    private static readonly PropertyInfo[] Slots = [.. ThemeBridge.SlotProperties()];

    /// <summary>The members of a slot that hold a colour or a list of them, by reflection, so a member a family adds is
    /// in the fixture with nothing written here.</summary>
    private static IEnumerable<PropertyInfo> Colours(Type slot, Type kind) =>
        slot.GetProperties().Where(property => property.SetMethod is { IsPublic: true }
            && (Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType) == kind);

    private static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary>The colour as the bridge writes it in a slot, read from the spreadsheet's.</summary>
    private static string Wire(ColorToken token)
    {
        using var json = JsonDocument.Parse(ThemeBridge.SlotJson(new SheetTheme { HeaderBackground = token }));
        return json.RootElement.GetProperty("headerBackground").GetRawText();
    }

    /// <summary>One form for a colour, whatever the slot and the member: the wire the fixture holds for each shape is
    /// the one every slot writes, a list's members included.</summary>
    [Theory]
    [MemberData(nameof(TokenShapes.Rows), MemberType = typeof(TokenShapes))]
    public void EverySlot_WritesAColourInTheOneForm(TokenShapes.Shape shape)
    {
        var wire = Wire(shape.Token);
        foreach (var slot in Slots.Select(property => property.PropertyType))
        {
            var record = Activator.CreateInstance(slot)!;
            var colours = Colours(slot, typeof(ColorToken)).ToArray();
            var lists = Colours(slot, typeof(IReadOnlyList<ColorToken>)).ToArray();
            foreach (var member in colours) member.SetValue(record, shape.Token);
            foreach (var member in lists) member.SetValue(record, new[] { shape.Token, shape.Token });

            using var json = JsonDocument.Parse(ThemeBridge.SlotJson(record));
            foreach (var member in colours)
                json.RootElement.GetProperty(Camel(member.Name)).GetRawText().Should().Be(wire, $"{slot.Name}.{member.Name}, {shape.Name}");
            foreach (var member in lists)
                json.RootElement.GetProperty(Camel(member.Name)).GetRawText().Should().Be($"[{wire},{wire}]", $"{slot.Name}.{member.Name}, {shape.Name}");
        }
    }

    private static readonly Type[] Nested = [typeof(VariantStyles), typeof(PartStyle), typeof(PartDiff)];

    /// <summary>Where a record holds a value of <paramref name="kind"/>, as the wire's own path, through the looks and the
    /// states it holds: <c>container.primary</c> for a part's look, <c>hover.background</c> for a colour of one. A look's
    /// fill is a brush (#2528), and a solid one crosses in a colour's own form, so it is a colour of the look too.</summary>
    private static IEnumerable<string> Paths(Type record, Type kind, string at = "") => record.GetProperties()
        .Where(property => property.SetMethod is { IsPublic: true })
        .Select(property => (property.Name, Type: Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType))
        .SelectMany(member => member.Type == kind || (kind == typeof(ThemeColor) && member.Type == typeof(ThemeBrush))
            ? [at + Camel(member.Name)]
            : Nested.Contains(member.Type) ? Paths(member.Type, kind, $"{at}{Camel(member.Name)}.")
            : Enumerable.Empty<string>());

    /// <summary>The record with every colour of every look it holds, and of each of their states, set to one token.</summary>
    private static object Filled(Type record, ColorToken token)
    {
        var filled = Activator.CreateInstance(record)!;
        foreach (var member in record.GetProperties().Where(property => property.SetMethod is { IsPublic: true }))
        {
            var type = Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType;
            if (type == typeof(ThemeColor)) member.SetValue(filled, (ThemeColor)token);
            else if (type == typeof(ThemeBrush)) member.SetValue(filled, (ThemeBrush)token);
            else if (Nested.Contains(member.PropertyType)) member.SetValue(filled, Filled(member.PropertyType, token));
        }
        return filled;
    }

    /// <summary>A part's look holds its colours a level or two under its slot, and a colour crosses there in the same form
    /// (#2568): a slot whose colours move into a look keeps its place in this census.</summary>
    [Theory]
    [MemberData(nameof(TokenShapes.Rows), MemberType = typeof(TokenShapes))]
    public void EveryLook_WritesAColourInTheOneForm(TokenShapes.Shape shape)
    {
        var wire = Wire(shape.Token);
        var seen = 0;
        foreach (var slot in Slots.Select(property => property.PropertyType))
        {
            using var json = JsonDocument.Parse(ThemeBridge.SlotJson(Filled(slot, shape.Token)));
            foreach (var path in Paths(slot, typeof(ThemeColor)))
            {
                path.Split('.').Aggregate(json.RootElement, (at, name) => at.GetProperty(name)).GetRawText()
                    .Should().Be(wire, $"{slot.Name}.{path}, {shape.Name}");
                seen++;
            }
        }
        seen.Should().BePositive("the button states its container as a look per variant");
    }

    /// <summary>A look's border holds a colour a side, inside the border's own wire form, and each crosses in the same
    /// form (#712).</summary>
    [Theory]
    [MemberData(nameof(TokenShapes.Rows), MemberType = typeof(TokenShapes))]
    public void ALooksBorder_WritesEverySidesColourInTheOneForm(TokenShapes.Shape shape)
    {
        var look = new PartStyle { Border = new ThemeBorder(1, (ThemeColor)shape.Token) };
        using var json = JsonDocument.Parse(
            ThemeBridge.SlotJson(new ButtonTheme { Container = new VariantStyles { All = look } }));

        var sides = json.RootElement.GetProperty("container").GetProperty("all").GetProperty("border").GetProperty("sides");
        sides.GetArrayLength().Should().Be(4);
        foreach (var side in sides.EnumerateArray())
            side[1].GetRawText().Should().Be(Wire(shape.Token), shape.Name);
    }

    private static string FixturePath([CallerFilePath] string sourcePath = "") => Path.Combine(
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..")),
        "src", "eQuantic.UI.Runtime", "src", "shared", "slot-colours.fixture.json");

    /// <summary>
    /// The fixture <c>slot-colours.spec.ts</c> reads: each shape of <see cref="TokenShapes"/> as the bridge writes it,
    /// beside what the token answers in .NET at each contrast level, every member of every slot that holds a colour, and
    /// every part's look a slot holds with the colours of one.
    /// The spec puts each shape in each member and reads it back. Refresh with <c>EQ_UPDATE_THEME_JSON=1</c>.
    /// </summary>
    [Fact]
    public void TheFixture_IsWhatTheBridgeWrites()
    {
        static string Leg(Color color) => $"{color.R} {color.G} {color.B} {color.A}";
        static JsonArray Names(IEnumerable<PropertyInfo> members) => new([.. members.Select(member => (JsonNode)Camel(member.Name))]);

        var fixture = new JsonObject
        {
            // The wire as one line of text: indented, each of its numbers would be a line of the file.
            ["shapes"] = new JsonArray([.. TokenShapes.All.Select(shape => (JsonNode)new JsonObject
            {
                ["name"] = shape.Name,
                ["wire"] = Wire(shape.Token),
                ["legs"] = new JsonArray(
                    Leg(shape.Token.Light), Leg(shape.Token.Dark), Leg(shape.Token.MoreLight), Leg(shape.Token.MoreDark),
                    Leg(shape.Token.MediumLight), Leg(shape.Token.MediumDark)),
            })]),
            ["colours"] = new JsonObject([.. Slots
                .Where(slot => Colours(slot.PropertyType, typeof(ColorToken)).Any())
                .Select(slot => KeyValuePair.Create(Camel(slot.Name), (JsonNode?)Names(Colours(slot.PropertyType, typeof(ColorToken)))))]),
            ["lists"] = new JsonObject([.. Slots
                .Where(slot => Colours(slot.PropertyType, typeof(IReadOnlyList<ColorToken>)).Any())
                .Select(slot => KeyValuePair.Create(Camel(slot.Name), (JsonNode?)Names(Colours(slot.PropertyType, typeof(IReadOnlyList<ColorToken>)))))]),
            // Where each slot holds a part's look, and where a look holds a colour: the spec puts the one under the other.
            ["looks"] = new JsonObject([.. Slots
                .Where(slot => Paths(slot.PropertyType, typeof(PartStyle)).Any())
                .Select(slot => KeyValuePair.Create(Camel(slot.Name), (JsonNode?)new JsonArray([.. Paths(slot.PropertyType, typeof(PartStyle)).Select(path => (JsonNode)path)])))]),
            ["lookColours"] = new JsonArray([.. Paths(typeof(PartStyle), typeof(ThemeColor)).Select(path => (JsonNode)path)]),
        };
        var written = FixtureJson.Write<JsonNode>(fixture);
        var path = FixturePath();

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_THEME_JSON") == "1")
        {
            File.WriteAllText(path, written);
            return;
        }

        File.Exists(path).Should().BeTrue($"the runtime's spec reads {path}: run once with EQ_UPDATE_THEME_JSON=1");
        File.ReadAllText(path).Should().Be(written,
            "slot-colours.fixture.json must be regenerated (EQ_UPDATE_THEME_JSON=1) whenever the bridge, a slot or the shapes change");
    }
}
