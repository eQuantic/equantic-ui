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

    private static string FixturePath([CallerFilePath] string sourcePath = "") => Path.Combine(
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..")),
        "src", "eQuantic.UI.Runtime", "src", "shared", "slot-colours.fixture.json");

    /// <summary>
    /// The fixture <c>slot-colours.spec.ts</c> reads: each shape of <see cref="TokenShapes"/> as the bridge writes it,
    /// beside what the token answers in .NET at each contrast level, and every member of every slot that holds a colour.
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
