using eQuantic.UI.Tests;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web.Build;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The SSR→client THEME BRIDGE (C# half). <see cref="ThemeBridge.SerializeJson"/> is the wire form the
/// server injects into <c>window.__EQ_THEME__</c>; the runtime rehydrates it (theme-bridge.spec.ts
/// round-trips it back to the generated <c>photonTheme</c>). The Photon serialization is pinned to a
/// shared fixture the vitest suite also reads, so a drift on either side fails a test. Refresh with
/// <c>EQ_UPDATE_THEME_JSON=1</c>.
/// </summary>
public class ThemeBridgeTests
{
    private static string FixturePath([CallerFilePath] string sourcePath = "")
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));
        return Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src", "shared", "theme-bridge.photon.json");
    }

    /// <summary>
    /// A role whose size follows the window crosses with its clamp (#652): without it the browser's
    /// role is the ceiling while the server's is fluid, and a component that sets the role as its
    /// override hydrates to another size. The family slot is held open with a null.
    /// </summary>
    [Fact]
    public void AFluidRole_CarriesItsClamp_AfterAnOpenFamilySlot()
    {
        var theme = new NamedFaceTests.RoleTheme(PhotonTheme.Instance, TypeRole.Display,
            PhotonTheme.Instance.Type(TypeRole.Display).WithFluidSize(34, 4.2f, 54));

        ThemeBridge.SerializeJson(theme).Should().Contain(",false,false,null,[34,4.2,54]]");
    }

    /// <summary>
    /// A fluid role's size, line box and tracking cross whole, so the browser divides the same
    /// floats the server did: four decimals of 60.49904 move the line height's last digit.
    /// </summary>
    [Fact]
    public void AFluidRole_CrossesItsSizeLineBoxAndTrackingWhole()
    {
        var style = new TypeStyle(79.49431f, 60.49904f, FontWeight.Bold, -1.234567f, TypeScaling.Linear(1, 1.3f)).WithFluidSize(10, 4.2f, 17.662743f);
        var theme = new NamedFaceTests.RoleTheme(PhotonTheme.Instance, TypeRole.Display, style);

        var json = ThemeBridge.SerializeJson(theme);

        json.Should().Contain($"\"display\":[{style.Size.ToString("R", System.Globalization.CultureInfo.InvariantCulture)},{style.LineHeight.ToString("R", System.Globalization.CultureInfo.InvariantCulture)},");
    }

    /// <summary>
    /// A style that does not follow the window crosses whole too (#343): every growing style divides its size, line box and
    /// tracking in the browser, and the twin's constructor compares a table's stop at 1 with the style's own size, so four
    /// decimals of 40/3 refused the table and the page threw as it booted.
    /// </summary>
    [Fact]
    public void AGrowingRole_CrossesItsNumbersWhole_AndATableTheBrowserAccepts()
    {
        const float size = 40f / 3, line = 52f / 3, tracking = -1f / 3;
        var table = TypeScaling.Stops(new TypeStop(1, size, line), new TypeStop(2, 24, 30));
        var theme = new NamedFaceTests.RoleTheme(PhotonTheme.Instance, TypeRole.Display,
            new TypeStyle(size, line, FontWeight.Bold, tracking, table));

        ThemeBridge.SerializeJson(theme).Should()
            .Contain("\"display\":[13.333333,17.333334,\"bold\",-0.33333334,[[1,13.333333,17.333334],[2,24,30]]]");
        DesignSystemTsGenerator.Generate(theme).Should()
            .Contain("display: new TypeStyle(13.333333, 17.333334, 'bold', -0.33333334, "
                + "TypeScaling.stops([new TypeStop(1, 13.333333015441895, 17.33333396911621), new TypeStop(2, 24, 30)])),");
    }

    /// <summary>A fluid size's floor, share and ceiling cross whole as well: the browser divides each of them (#343).</summary>
    [Fact]
    public void AFluidRole_CrossesItsClampWhole()
    {
        var theme = new NamedFaceTests.RoleTheme(PhotonTheme.Instance, TypeRole.Display,
            new TypeStyle(100f / 3, 40, FontWeight.Bold, 0, TypeScaling.Platform).WithFluidSize(40f / 3, 10f / 3, 100f / 3));

        ThemeBridge.SerializeJson(theme).Should().Contain(",null,[13.333333,3.3333333,33.333332]]");
    }

    /// <summary>Every member of the theme reaches the browser: a theme that overrides <c>Code</c> coloured a
    /// CodeBlock with its palette on the server and on Photon, and with the default one in the browser (#936).</summary>
    [Fact]
    public void ATheme_ThatOverridesCode_CarriesItsPalette()
    {
        var ink = new ColorToken(new Color(1, 2, 3, 255));
        var theme = new NamedFaceTests.RoleTheme(PhotonTheme.Instance, TypeRole.Display, PhotonTheme.Instance.Type(TypeRole.Display),
            kind => kind == CodeTokenKind.Keyword ? ink : ((IAppTheme)PhotonTheme.Instance).Code(kind));

        var json = ThemeBridge.SerializeJson(theme);

        json.Should().Contain("\"code\":{").And.Contain("\"keyword\":[[1,2,3,");
        foreach (var kind in Enum.GetValues<CodeTokenKind>())
            json.Should().Contain($"\"{char.ToLowerInvariant(kind.ToString()[0])}{kind.ToString()[1..]}\":[[");
    }

    [Fact]
    public void PhotonSerialization_MatchesTheSharedFixture()
    {
        var json = ThemeBridge.SerializeJson(PhotonTheme.Instance);
        var path = FixturePath();

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_THEME_JSON") == "1")
        {
            File.WriteAllText(path, json);
            return;
        }

        File.Exists(path).Should().BeTrue(
            $"the runtime ships the theme-bridge fixture at {path} — run once with EQ_UPDATE_THEME_JSON=1");
        File.ReadAllText(path).Should().Be(json,
            "theme-bridge.photon.json must be regenerated (EQ_UPDATE_THEME_JSON=1) whenever the Photon tokens change");
    }

    [Fact]
    public void Serialization_CarriesTheThemeIdentity_SoTheClientRendersTheSelectedTheme()
    {
        var photon = ThemeBridge.SerializeJson(PhotonTheme.Instance);
        var material = ThemeBridge.SerializeJson(MaterialTheme.Instance, Record);

        // Photon primary base = #0050A0 (0,80,160); Material's M3 baseline primary = #6750A4 (103,80,164).
        photon.Should().Contain("\"primary\":[[[0,80,160,255]");
        material.Should().Contain("\"primary\":[[[103,80,164,255]");

        // A distinct theme yields a distinct blob — the bridge is what makes the client match the SSR.
        material.Should().NotBe(photon);

        // The wire shape is complete: surfaces, per-variant groups, the type scale, elevations, shape.
        foreach (var key in new[] { "surfaces", "disabledOpacity", "variants", "type", "elevations", "shape" })
            material.Should().Contain($"\"{key}\":");
        material.Should().Contain("\"tertiary\":", "M3 adds the tertiary role");
    }

    [Fact]
    public void SeededMaterial_SerializesTheDerivedColors()
    {
        // A brand seed flows all the way to the wire: eQuantic blue #0050A0 → a blue-dominant primary.
        var blue = ThemeBridge.SerializeJson(MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x50, 0xA0)), Record);
        blue.Should().NotBe(ThemeBridge.SerializeJson(MaterialTheme.Instance, Record),
            "a seeded theme differs from the fixed baseline on the wire");
    }

    /// <summary>
    /// The spreadsheet's slot crosses as the data palette does (#995), with the members it names, so the browser
    /// draws the grid the server drew. A theme that answers no slot, which is every theme the SDK ships, crosses none,
    /// as it names none: the browser derives the tones a formula's references are drawn in from its series, as Photon
    /// does (#989), so `theme.Sheet is null` is the same answer on both targets.
    /// </summary>
    [Fact]
    public void TheSheetSlot_CrossesWithTheMembersItNames_AndNoneForAThemeThatNamesNone()
    {
        var bare = System.Text.Json.JsonDocument.Parse(ThemeBridge.SerializeJson(PhotonTheme.Instance)).RootElement;
        bare.TryGetProperty("sheet", out _).Should().BeFalse("Photon names no spreadsheet slot");

        var gridline = new ColorToken(Color.FromRgb(0x12, 0x34, 0x56), Color.FromRgb(0x65, 0x43, 0x21));
        var json = ThemeBridge.SerializeJson(new SheetSlotTheme(PhotonTheme.Instance, new SheetTheme { Gridline = gridline }));

        var sheet = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("sheet");
        sheet.EnumerateObject().Select(p => p.Name).Should().Equal(["gridline"], "the tones are not resolved for a slot");
        sheet.GetProperty("gridline")[0].EnumerateArray().Select(v => v.GetDouble()).Take(3)
            .Should().Equal(0x12, 0x34, 0x56);
    }

    // ---- a theme's own values (#2464) ------------------------------------------------------------

    /// <summary>A record of the theme's values as the server writes one: a Server Action's result's wire.</summary>
    private static string Record(object record) => JsonSerializer.Serialize(record, record.GetType(), EqJson.Options);

    /// <summary>An app's inks: one colour with its More legs, one without, so the browser can tell a token that
    /// steps up at More from one that does not.</summary>
    public sealed record CuraInks
    {
        public ColorToken Forest { get; init; } =
            new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB))
                .WithMore(Color.FromRgb(0x0B, 0x3A, 0x2E), Color.FromRgb(0xC8, 0xEC, 0xD2));

        public ColorToken Paper { get; init; } = new(Color.White, Color.FromRgb(0x1C, 0x17, 0x15));
    }

    /// <summary>An app's type: a style that names a face with its files, is italic and follows the window.</summary>
    public sealed record CuraType
    {
        public TypeStyle Lead { get; init; } =
            new TypeStyle(21, 30, FontWeight.SemiBold, 0.2f, TypeScaling.Linear(1, 1.3f), Italic: true,
                    Family: new FontFamily("Fraunces", new FontFile("Cura.App", "eQuantic.UI.Fonts/Fraunces-Italic.ttf", 300, 700, Italic: true)))
                .WithFluidSize(18, 2.5f, 24);

        /// <summary>A style that grows by a table, whose numbers are no double's: a quotient, and sizes in tenths.</summary>
        public TypeStyle Caption { get; init; } = new(13.6f, 16.4f, FontWeight.Regular, 0,
            TypeScaling.Stops(new TypeStop(14f / 17, 11.2f, 14.1f), new TypeStop(1, 13.6f, 16.4f), new TypeStop(53f / 17, 43.3f, 50.2f)));

        public string Motto { get; init; } = "</script><script>alert(1)</script>";
    }

    /// <summary>
    /// An app's looks: a part look whose colours are a literal laid over a role, a state layer of one role over another, and
    /// a role at a third, the three shapes a colour has when it holds another (#2568's review).
    /// </summary>
    public sealed record CuraLooks
    {
        public PartStyle Ink { get; init; } = new()
        {
            Foreground = ((ThemeColor)new CuraInks().Forest).Over(ColorRole.Base),
            Hover = new PartDiff { Background = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base) },
            Pressed = new PartDiff { Background = ColorRole.Pressed.WithOpacity(1f / 3f) },
        };
    }

    /// <summary>A slot record that holds a type style, which no slot of the vocabulary does yet.</summary>
    private sealed record LeadSlot(TypeStyle Lead);

    /// <summary>A slot's type style crosses as the type scale writes a role: five numbers lost its face, its slant,
    /// its mono flag and its fluid size in the browser.</summary>
    [Fact]
    public void ASlotsTypeStyle_CrossesAsARoleOfTheScaleDoes()
    {
        var lead = new CuraType().Lead;
        var role = new NamedFaceTests.RoleTheme(PhotonTheme.Instance, TypeRole.Display, lead);

        using var slot = JsonDocument.Parse(ThemeBridge.SlotJson(new LeadSlot(lead)));
        using var scale = JsonDocument.Parse(ThemeBridge.SerializeJson(role));

        var written = slot.RootElement.GetProperty("lead");
        written.GetRawText().Should().Be(scale.RootElement.GetProperty("type").GetProperty("display").GetRawText());
        written.GetArrayLength().Should().Be(9, "the tail carries the mono flag, the slant, the face and the fluid size");
    }

    /// <summary>A record no wire can carry: a delegate.</summary>
    public sealed record Picker
    {
        public Func<int, ColorToken> Pick { get; init; } = _ => new ColorToken(Color.Black);
    }

    private static IAppTheme Cura() => PhotonTheme.Instance.With(values: [new CuraInks(), new CuraType()]);

    /// <summary>A theme that carries no record sends what it always sent: Photon's is the pinned fixture above, and it
    /// names no <c>values</c> member, handed a writer or not.</summary>
    [Fact]
    public void AThemeWithNoValues_SendsTheJsonItAlwaysSent()
    {
        var bare = ThemeBridge.SerializeJson(PhotonTheme.Instance);
        bare.Should().NotContain("\"values\"", "PhotonTheme carries no record");
        ThemeBridge.SerializeJson(PhotonTheme.Instance, Record).Should().Be(bare, "the writer writes records, and there are none");
    }

    /// <summary>Material's theme carries its colour roles, so they cross with it, under the record's full name and as
    /// the writer writes them; and a caller that hands no writer is refused, naming the record, rather than sending a
    /// theme the browser's read of a role would fail on.</summary>
    [Fact]
    public void MaterialsTheme_CarriesItsRoles()
    {
        foreach (var theme in new[] { MaterialTheme.Instance, MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x50, 0xA0)) })
        {
            using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(theme, Record));

            var values = json.RootElement.GetProperty("values");
            values.EnumerateObject().Select(member => member.Name)
                .Should().Equal(typeof(MaterialColorRoles).FullName, typeof(MaterialTypeScale).FullName);
            values.GetProperty(typeof(MaterialColorRoles).FullName!).GetRawText()
                .Should().Be(Record(theme.Value<MaterialColorRoles>()));

            var bare = () => ThemeBridge.SerializeJson(theme);
            bare.Should().Throw<InvalidOperationException>().WithMessage("*MaterialColorRoles*");
        }
    }

    /// <summary>Each record crosses under its type's full name, in the order the theme gives them, as the writer
    /// a Server Action's result is written by writes it.</summary>
    [Fact]
    public void AThemeWithTwoRecords_WritesBothUnderTheirFullNames()
    {
        var theme = Cura();

        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(theme, Record));

        var values = json.RootElement.GetProperty("values");
        values.EnumerateObject().Select(member => member.Name).Should().Equal(
            typeof(CuraInks).FullName, typeof(CuraType).FullName);
        values.GetProperty(typeof(CuraInks).FullName!).GetRawText().Should().Be(Record(new CuraInks()));
        values.GetProperty(typeof(CuraType).FullName!).GetRawText().Should().Be(Record(new CuraType()));
    }

    /// <summary>A record the writer refuses names the record and, through the writer's own words, the member.</summary>
    [Fact]
    public void ARecordWithAMemberThatHasNoForm_ThrowsNamingTheMember()
    {
        var theme = PhotonTheme.Instance.With(values: [new Picker()]);

        var write = () => ThemeBridge.SerializeJson(theme, Record);

        write.Should().Throw<InvalidOperationException>().WithMessage("*Picker*cannot cross*Pick*");
    }

    /// <summary>A theme that carries records cannot be written without the writer: its JSON would leave them out,
    /// and the browser's read would fail where the server's did not.</summary>
    [Fact]
    public void AThemeWithRecords_AndNoWriter_Throws()
    {
        var write = () => ThemeBridge.SerializeJson(Cura());

        write.Should().Throw<InvalidOperationException>().WithMessage("*CuraInks, CuraType*without the function that writes a record*");
    }

    private static string ValuesFixturePath([CallerFilePath] string sourcePath = "") => Path.Combine(
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..")),
        "src", "eQuantic.UI.Runtime", "src", "shared", "theme-values.fixture.json");

    /// <summary>
    /// The fixture <c>theme-bridge.spec.ts</c> revives: the <c>values</c> the bridge writes for <see cref="Cura"/>, the
    /// hydration map eqc writes into each record's twin (<see cref="HydrationSpec.Members"/>, read from this assembly's
    /// own records), and what .NET holds in each member, written from the records and not from the JSON. Neither side
    /// reads only its own expectation. Refresh with <c>EQ_UPDATE_THEME_JSON=1</c>.
    /// </summary>
    [Fact]
    public void TheValuesFixture_IsWhatTheBridgeWrites()
    {
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(Cura(), Record));
        var inks = new CuraInks();
        var type = new CuraType();
        var fixture = new JsonObject
        {
            ["values"] = JsonNode.Parse(json.RootElement.GetProperty("values").GetRawText()),
            ["twins"] = new JsonObject
            {
                [typeof(CuraInks).FullName!] = Twin(typeof(CuraInks)),
                [typeof(CuraType).FullName!] = Twin(typeof(CuraType)),
            },
            ["expected"] = new JsonObject
            {
                ["forest"] = Legs(inks.Forest),
                ["paper"] = Legs(inks.Paper),
                ["lead"] = new JsonObject
                {
                    ["size"] = type.Lead.Size,
                    ["lineHeight"] = type.Lead.LineHeight,
                    ["italic"] = type.Lead.Italic,
                    ["family"] = type.Lead.Family!.Name,
                    ["files"] = new JsonArray([.. type.Lead.Family.Files.Select(file => (JsonNode)$"{file.Assembly}/{file.Resource}/{file.MinWeight}/{file.MaxWeight}/{file.Italic}")]),
                    ["fluid"] = new JsonArray(type.Lead.Fluid!.Value.Min, type.Lead.Fluid.Value.PercentOfWindow, type.Lead.Fluid.Value.Max),
                },
                ["caption"] = new JsonArray([.. type.Caption.Scaling.Table!.Select(stop => (JsonNode)new JsonArray(stop.Scale, stop.Size, stop.LineHeight))]),
                ["motto"] = type.Motto,
            },
            // A part look held by a theme's own record (#2568's review): what the bridge writes, the hydration eqc writes into the
            // twin, and what .NET holds, which the browser's revival is read against.
            ["looks"] = Looks(),
            // A slot that holds the same style, as the slot writer writes it (design.md decision 8): the browser reads
            // a slot's type style as a role's, its face, slant and fluid size included.
            ["slot"] = JsonNode.Parse(ThemeBridge.SlotJson(new LeadSlot(type.Lead))),
        };
        var written = FixtureJson.Write<JsonNode>(fixture);
        var path = ValuesFixturePath();

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_THEME_JSON") == "1")
        {
            File.WriteAllText(path, written);
            return;
        }

        File.Exists(path).Should().BeTrue($"the runtime's spec reads {path} — run once with EQ_UPDATE_THEME_JSON=1");
        File.ReadAllText(path).Should().Be(written,
            "theme-values.fixture.json must be regenerated (EQ_UPDATE_THEME_JSON=1) whenever the bridge or the records change");
    }

    private static JsonObject Looks()
    {
        var theme = PhotonTheme.Instance.With(values: [new CuraLooks()]);
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(theme, Record));
        var ink = new CuraLooks().Ink;
        static JsonNode Leg(Color c) => new JsonArray(c.R, c.G, c.B, c.A);
        static JsonArray Resolved(ColorToken? token) => token is { } t
            ? new JsonArray(Leg(t.Light), Leg(t.Dark), Leg(t.MoreLight), Leg(t.MoreDark), Leg(t.MediumLight), Leg(t.MediumDark))
            : new JsonArray();
        return new JsonObject
        {
            ["values"] = JsonNode.Parse(json.RootElement.GetProperty("values").GetRawText()),
            ["twin"] = Twin(typeof(CuraLooks)),
            ["expected"] = new JsonObject
            {
                ["foregroundToken"] = Legs(ink.Foreground!.Value.Token!.Value),
                ["foregroundUnder"] = "base",
                ["hoverRole"] = "onBase",
                ["hoverOpacity"] = (double)ink.Hover!.Background!.Value.Colors[0].Opacity,
                ["hoverUnder"] = "base",
                ["pressedOpacity"] = (double)ink.Pressed!.Background!.Value.Colors[0].Opacity,
                ["hoverResolved"] = Resolved(((SolidBrush)ink.Hover.Background.Value.Resolve(PhotonTheme.Instance)!).Color),
                ["foregroundResolved"] = Resolved(ink.Foreground.Value.Resolve(PhotonTheme.Instance)),
            },
        };
    }

    /// <summary>What a token answers, each leg as the browser holds a colour: its four legs, the More ones the Standard
    /// ones where the token states no other, and whether it steps up at More.</summary>
    private static JsonObject Legs(ColorToken token)
    {
        static JsonObject Rgba(Color color) => new() { ["r"] = color.R, ["g"] = color.G, ["b"] = color.B, ["a"] = color.A };
        return new JsonObject
        {
            ["light"] = Rgba(token.Light),
            ["dark"] = Rgba(token.Dark),
            ["moreLight"] = Rgba(token.MoreLight),
            ["moreDark"] = Rgba(token.MoreDark),
            ["differsAtMore"] = token.DiffersAtMore,
        };
    }

    /// <summary>The twin eqc writes for <paramref name="record"/>: its name, its <c>$hydration</c> map as the JS
    /// literal eqc emits, and the runtime's twins that map names.</summary>
    private static JsonObject Twin(Type record)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Append(typeof(ColorToken).Assembly.Location)
            .Append(record.Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => TestReferences.Of(path));
        var compilation = CSharpCompilation.Create("Reader", [], references);
        var symbol = compilation.GetTypeByMetadataName(record.FullName!)
            ?? throw new InvalidOperationException($"{record.FullName} is not in the compilation");
        var runtime = new SortedSet<string>(StringComparer.Ordinal);
        var hydration = HydrationSpec.Members(symbol, new HashSet<string>(), runtime)
            ?? throw new InvalidOperationException($"{record.Name} needs no hydration, which a record of tokens does");
        return new JsonObject
        {
            ["name"] = record.Name,
            ["hydration"] = hydration,
            ["runtime"] = new JsonArray([.. runtime.Select(name => (JsonNode)name)]),
        };
    }
}
