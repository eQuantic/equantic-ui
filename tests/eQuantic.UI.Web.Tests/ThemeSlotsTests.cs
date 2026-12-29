using System.Reflection;
using System.Text.Json;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The theme slots' mechanism (E6a, #1241; <c>docs/ELEMENT-TREE-PLAN.md</c> §3.10): the control ladder and
/// the Button reach a component in the slot order, every member of the theme crosses to the browser in its
/// JSON, and <see cref="AppThemeExtensions.With"/> replaces a slot and forwards the rest.
/// </summary>
public class ThemeSlotsTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    // ---- every member crosses -------------------------------------------------------------------

    /// <summary>
    /// Each member of <see cref="IAppTheme"/> and the JSON key it crosses under. A member this table does
    /// not name fails the test that reads it, so a member added to the theme without a way to the browser
    /// is a build failure rather than a palette that changes after hydration (#936).
    /// </summary>
    private static readonly Dictionary<string, string?> CrossesAs = new(StringComparer.Ordinal)
    {
        [nameof(IAppTheme.OnSelection)] = "onSelection",
        [nameof(IAppTheme.Colors)] = "variants",
        [nameof(IAppTheme.Type)] = "type",
        [nameof(IAppTheme.MonoFamily)] = "monoFamily",
        [nameof(IAppTheme.TextFamily)] = "textFamily",
        [nameof(IAppTheme.Elevation)] = "elevations",
        [nameof(IAppTheme.Shape)] = "shape",
        [nameof(IAppTheme.DisabledOpacity)] = "disabledOpacity",
        [nameof(IAppTheme.Data)] = "data",
        [nameof(IAppTheme.Sheet)] = "sheet",
        [nameof(IAppTheme.Code)] = "code",
        [nameof(IAppTheme.Controls)] = "controls",
        [nameof(IAppTheme.Button)] = "button",
        [nameof(IAppTheme.IconButton)] = "iconButton",
        [nameof(IAppTheme.Input)] = "input",
        [nameof(IAppTheme.SelectionControls)] = "selectionControls",
        [nameof(IAppTheme.Segmented)] = "segmented",
        [nameof(IAppTheme.Chip)] = "chip",
        [nameof(IAppTheme.Modal)] = "modal",
        [nameof(IAppTheme.Menu)] = "menu",
        [nameof(IAppTheme.Notice)] = "notice",
        [nameof(IAppTheme.Progress)] = "progress",
        [nameof(IAppTheme.Card)] = "card",
        [nameof(IAppTheme.Navigation)] = "navigation",
        [nameof(IAppTheme.List)] = "list",
        [nameof(IAppTheme.Table)] = "table",
        [nameof(IAppTheme.Badge)] = "badge",
        [nameof(IAppTheme.Calendar)] = "calendar",
        [nameof(IAppTheme.Markdown)] = "markdown",
        [nameof(IAppTheme.Sortable)] = "sortable",
        [nameof(IAppTheme.Spacing)] = "spacing",
        [nameof(IAppTheme.Values)] = "values",
    };

    /// <summary>A record of the theme's values as the server writes one, in the wire a Server Action's result uses.</summary>
    private static string Record(object record) =>
        JsonSerializer.Serialize(record, record.GetType(), eQuantic.UI.Server.Json.EqJson.Options);

    /// <summary>
    /// The theme's JSON names each key once. A slot crosses under its member's camel-cased name beside the
    /// theme's own keys, so a slot named like one of them would write it twice, and the browser keeps the
    /// last: the surfaces' slot, named <c>Surfaces</c> at first, would have shadowed the surface colours
    /// (#1243).
    /// </summary>
    [Fact]
    public void TheThemesJson_NamesEachKeyOnce()
    {
        var json = System.Text.Encoding.UTF8.GetBytes(ThemeBridge.SerializeJson(new EveryMemberTheme(Photon), Record));
        var reader = new Utf8JsonReader(json);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var twice = new List<string>();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == 1
                && !seen.Add(reader.GetString()!))
                twice.Add(reader.GetString()!);
        }

        seen.Should().Contain(["surfaces", "modal", "controls", "button"]);
        twice.Should().BeEmpty("a key written twice is read once by the browser, and the other value is lost");
    }

    /// <summary>
    /// The default scale does not cross as a key (a theme with no opinion sends the payload it always sent), and the browser's
    /// theme carries it all the same: <c>materializeTheme</c> fills it in and the generated Photon theme states it, which the
    /// runtime's <c>space-scale.spec.ts</c> holds (transpiled <c>context.Theme.Spacing</c> reads <c>theme.spacing</c>).
    /// </summary>
    [Fact]
    public void TheDefaultScale_CrossesByTheBrowsersOwnDefault_NotByAKey()
    {
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon));

        json.RootElement.TryGetProperty("spacing", out _).Should().BeFalse();
        Photon.Spacing.Should().Be(SpaceScale.Default);
        GeneratedSpacingLine(Photon).Should().Be("  spacing: SpaceScale.default,");
    }

    [Fact]
    public void AnotherScale_IsGeneratedAsTheConfigBagTheTwinTakes()
    {
        GeneratedSpacingLine(Photon.With(spacing: SpaceScale.OnGrid(6))).Should().Be(
            "  spacing: new SpaceScale({ s1: 6, s2: 12, s3: 18, s4: 24, s5: 30, s6: 36, s8: 48, s10: 60, s12: 72, s16: 96 }),");
    }

    private static string GeneratedSpacingLine(IAppTheme theme) =>
        eQuantic.UI.Web.Build.DesignSystemTsGenerator.Generate(theme).Split('\n').Single(line => line.StartsWith("  spacing:", StringComparison.Ordinal));

    [Fact]
    public void EveryMemberOfTheTheme_CrossesToTheBrowser()
    {
        var theme = new EveryMemberTheme(Photon);
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(theme, Record));
        var root = json.RootElement;
        var surfaces = root.GetProperty("surfaces");

        var missing = new List<string>();
        foreach (var member in typeof(IAppTheme).GetMembers(BindingFlags.Public | BindingFlags.Instance)
                     .Where(member => member is PropertyInfo || member is MethodInfo { IsSpecialName: false })
                     .Select(member => member.Name).Distinct())
        {
            var property = typeof(IAppTheme).GetProperty(member);
            if (property?.PropertyType == typeof(ColorToken))
            {
                if (!surfaces.TryGetProperty(char.ToLowerInvariant(member[0]) + member[1..], out _))
                    missing.Add($"{member}: no surfaces entry");
                continue;
            }
            if (!CrossesAs.TryGetValue(member, out var key))
            {
                missing.Add($"{member}: no key in this table, so nothing says how it crosses");
                continue;
            }
            if (key is not null && !root.TryGetProperty(key, out _))
                missing.Add($"{member}: \"{key}\" is not in the theme's JSON");
        }

        missing.Should().BeEmpty("every member of the theme reaches the browser, or a re-render there answers another theme");
    }

    /// <summary>
    /// Every member of every slot has a form in the theme's JSON: each slot record, every member set,
    /// written and read back by name, nested records included. A member of a kind the writer has no form
    /// for throws there, so a slot a family adds is held here with nothing written.
    /// </summary>
    [Fact]
    public void EveryMemberOfEverySlot_CrossesUnderItsName()
    {
        var slots = ThemeBridge.SlotProperties().Select(property => property.PropertyType).ToList();
        slots.Should().Contain([typeof(SheetTheme), typeof(ControlsTheme), typeof(ButtonTheme)]);

        var missing = new List<string>();
        foreach (var slot in slots)
        {
            var record = Populated(slot);
            using var json = JsonDocument.Parse(ThemeBridge.SlotJson(record));
            Walk(slot.Name, record, json.RootElement, missing);
        }

        missing.Should().BeEmpty("a slot member the browser never reads is a look the page loses when it hydrates");
    }

    /// <summary>
    /// Insets in a slot cross with each side as it was given (#2468): a literal is the bare number it always was, and a
    /// step its rung and how many times over. <c>theme-slots.spec.ts</c> reads this very text.
    /// </summary>
    [Fact]
    public void InsetsOfASlot_CrossALiteralAsItsNumber_AndAStepAsItsRung()
    {
        ThemeBridge.SlotJson(new ModalTheme { DialogPadding = new EdgeInsets(new Space(SpaceStep.S4, 1), 2 * new Space(SpaceStep.S2, 1), 8, 2.5f) })
            .Should().Contain("\"dialogPadding\":[[\"s4\",1],[\"s2\",2],8,2.5]");
        ThemeBridge.SlotJson(new ModalTheme { DialogPadding = EdgeInsets.Symmetric(24, 8) }).Should().Contain("\"dialogPadding\":[24,8,24,8]");
    }

    /// <summary>
    /// A slot's own distance crosses as a side of its insets does (#2469), in a slot and in the control ladder.
    /// <c>theme-slots.spec.ts</c> reads this very text.
    /// </summary>
    [Fact]
    public void ADistanceOfASlot_CrossesALiteralAsItsNumber_AndAStepAsItsRung()
    {
        ThemeBridge.SlotJson(new ListTheme { ItemGap = 2 * new Space(SpaceStep.S2, 1), ItemPaddingX = 24 })
            .Should().Be("""{"itemPaddingX":24,"itemGap":["s2",2]}""");
        ThemeBridge.SlotJson(new ControlsTheme
        {
            Gap = new SpaceLadder { Medium = 8, Large = new Space(SpaceStep.S3, 1) },
            PaddingX = new SpaceDensityLadder { Compact = new SpaceLadder { Small = new Space(SpaceStep.S2, 1) } },
        }).Should().Be("""{"paddingX":{"compact":{"small":["s2",1]}},"gap":{"medium":8,"large":["s3",1]}}""");
    }

    private static void Walk(string path, object record, JsonElement written, List<string> missing)
    {
        foreach (var property in SlotMembers(record.GetType()))
        {
            var name = char.ToLowerInvariant(property.Name[0]) + property.Name[1..];
            if (!written.TryGetProperty(name, out var value)) { missing.Add($"{path}.{name}"); continue; }
            if (IsRecord(property.PropertyType)) Walk($"{path}.{name}", property.GetValue(record)!, value, missing);
        }
    }

    private static IEnumerable<PropertyInfo> SlotMembers(Type record) =>
        record.GetProperties().Where(property => property.SetMethod is { IsPublic: true });

    private static bool IsRecord(Type type) =>
        type is { IsClass: true } && type.Assembly == typeof(IAppTheme).Assembly && type != typeof(string);

    /// <summary>A slot record with every member set to a value of its kind.</summary>
    private static object Populated(Type record, int seed = 1)
    {
        var instance = Activator.CreateInstance(record)!;
        foreach (var property in SlotMembers(record))
        {
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            object value = type switch
            {
                _ when type == typeof(float) => (float)seed,
                _ when type == typeof(int) => seed,
                _ when type == typeof(bool) => seed == 1,
                { IsEnum: true } => Enum.GetValues(type).GetValue((seed - 1) % Enum.GetValues(type).Length)!,
                _ when type == typeof(ColorToken) => new ColorToken(seed == 1 ? Color.Black : Color.FromRgb((byte)seed, 0, 0)),
                _ when type == typeof(IReadOnlyList<ColorToken>) => new List<ColorToken> { new(Color.FromRgb((byte)seed, 1, 2)) },
                _ when type == typeof(Space) => new Space(SpaceStep.S4, seed),
                _ when type == typeof(EdgeInsets) => new EdgeInsets(seed, 2, 3, 4),
                _ when type == typeof(TypeStyle) => TypeStyle.OfSize(12 + seed, FontWeight.SemiBold, 0f, TypeScaling.Platform),
                // A colour of a part look: a role, a different one for each seed, so a merge that keeps the wrong one shows.
                _ when type == typeof(ThemeColor) => (ThemeColor)Enum.GetValues<ColorRole>()[seed - 1],
                _ when type == typeof(ThemeBrush) => (ThemeBrush)Enum.GetValues<ColorRole>()[seed - 1],
                _ when type == typeof(CornerRadii) => new CornerRadii(seed, seed + 1, seed + 2, seed + 3),
                _ when type == typeof(SizeValue) => SizeValue.Fixed(10f * seed),
                _ when type == typeof(TransitionSpec) => TransitionSpec.Colors(100f * seed),
                _ when IsRecord(type) => Populated(type, seed),
                _ => throw new NotSupportedException($"{record.Name}.{property.Name} is a {type.Name}, which this test cannot set"),
            };
            property.SetValue(instance, value);
        }
        return instance;
    }

    /// <summary>
    /// A theme that names no spreadsheet slot crosses none, so the browser's <c>theme.sheet</c> is null as the C#
    /// <c>theme.Sheet</c> is, and it derives the tones a formula's references are drawn in (#989). A theme that names them
    /// crosses them as it named them, tone by tone and leg by leg.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSheetSlot_IsTheThemes_NotOneTheServerResolved(bool material)
    {
        IAppTheme theme = material ? MaterialTheme.Instance : Photon;
        theme.Sheet.Should().BeNull("the shipped themes name no spreadsheet slot");
        using (var bare = JsonDocument.Parse(ThemeBridge.SerializeJson(theme, Record)))
            bare.RootElement.TryGetProperty("sheet", out _).Should().BeFalse("a theme with no slot crosses none");

        var named = new ColorToken[]
        {
            new(Color.FromRgb(1, 2, 3), Color.FromRgb(4, 5, 6)),
            new ColorToken(Color.FromRgb(7, 8, 9)).WithMore(Color.FromRgb(10, 11, 12), Color.FromRgb(13, 14, 15)),
        };
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(new SheetSlotTheme(theme, new SheetTheme { References = named }), Record));
        var written = json.RootElement.GetProperty("sheet").GetProperty("references").EnumerateArray().ToList();
        written.Should().HaveCount(named.Length);
        for (var i = 0; i < named.Length; i++)
        {
            Leg(written[i], 0).Should().Be(named[i].Light, $"tone {i}'s light leg");
            Leg(written[i], 1).Should().Be(named[i].Dark, $"tone {i}'s dark leg");
            var legs = written[i].GetArrayLength();
            (legs == 4 ? Leg(written[i], 2) : named[i].Light).Should().Be(named[i].MoreLight, $"tone {i}'s more-light leg");
            (legs == 4 ? Leg(written[i], 3) : named[i].Dark).Should().Be(named[i].MoreDark, $"tone {i}'s more-dark leg");
        }
    }

    private static Color Leg(JsonElement token, int leg)
    {
        var rgba = token[leg];
        return Color.FromRgba((byte)rgba[0].GetInt32(), (byte)rgba[1].GetInt32(), (byte)rgba[2].GetInt32(), (byte)rgba[3].GetInt32());
    }

    [Fact]
    public void ASlot_CrossesWithTheRungsItNames_AndNothingElse()
    {
        var slot = new ControlsTheme
        {
            Height = new DensityLadder { Comfortable = new SizeLadder { Medium = 52 } },
        };
        ThemeBridge.SlotJson(slot).Should().Be("{\"height\":{\"comfortable\":{\"medium\":52}}}");

        // Laid over Photon's ladder, the theme crosses Photon's rungs with the one it named.
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon.With(controls: slot)));
        var comfortable = json.RootElement.GetProperty("controls").GetProperty("height").GetProperty("comfortable");
        comfortable.GetProperty("medium").GetSingle().Should().Be(52);
        comfortable.GetProperty("small").GetSingle().Should().Be(Photon.Controls!.Height!.Comfortable!.Small!.Value);
    }

    [Fact]
    public void TheCodePalette_CrossesKindByKind()
    {
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon));
        var code = json.RootElement.GetProperty("code");
        code.EnumerateObject().Select(kind => kind.Name)
            .Should().BeEquivalentTo(Enum.GetNames<CodeTokenKind>().Select(name => char.ToLowerInvariant(name[0]) + name[1..]));
    }

    /// <summary>The slots <see cref="AppThemeExtensions.With"/> takes, after the theme it extends: every parameter but the scale
    /// of the spacing, which is one grid laid over the theme's whole and no record to merge (#2448).</summary>
    private static IEnumerable<ParameterInfo> SlotParameters() =>
        typeof(AppThemeExtensions).GetMethod(nameof(AppThemeExtensions.With))!.GetParameters().Skip(1)
            .Where(parameter => parameter.ParameterType != typeof(SpaceScale));

    private static IEnumerable<string> Names<T>() => typeof(T).GetProperties()
        .Where(property => property.Name != "EqualityContract")
        .Select(property => char.ToLowerInvariant(property.Name[0]) + property.Name[1..]);

    // ---- a slot that is its record's default (#2568's review) -----------------------------------------------------------

    /// <summary>
    /// The server answers a Button slot, and so does the browser: a slot that IS its record's default is written as the marker
    /// <c>"default"</c>, which the browser reads as that default, so the members are not repeated in every page and the slot is
    /// not lost either. A theme that answers none writes none, which is another thing.
    /// </summary>
    [Fact]
    public void ASlotThatIsItsRecordsDefault_CrossesAsAMarker_AndASlotThatIsNoneCrossesNone()
    {
        using var photon = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon));
        photon.RootElement.GetProperty("button").GetString().Should().Be("default");
        photon.RootElement.GetProperty("controls").ValueKind.Should().Be(JsonValueKind.Object, "a slot with members of its own is still written whole");

        using var none = JsonDocument.Parse(ThemeBridge.SerializeJson(new NoButtonTheme(Photon)));
        none.RootElement.TryGetProperty("button", out _).Should().BeFalse("a theme that answers no Button slot writes none");
    }

    [Fact]
    public void ASlotLaidOverTheDefault_CrossesWhole_BecauseItIsNoLongerTheDefault()
    {
        var themed = Photon.With(button: new ButtonTheme { MinWidth = 88 });

        themed.Button!.Container.Should().Be(ButtonTheme.Default.Container, "With lays the slot over the default the theme answers");
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(themed));
        var button = json.RootElement.GetProperty("button");
        button.ValueKind.Should().Be(JsonValueKind.Object);
        button.GetProperty("minWidth").GetSingle().Should().Be(88);
        button.GetProperty("container").GetProperty("primary").GetProperty("background").GetProperty("role").GetString().Should().Be("base");
    }

    /// <summary>The wrapped theme with no Button slot, the way an app's own theme answers none.</summary>
    private sealed class NoButtonTheme(IAppTheme inner) : IAppTheme
    {
        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => inner.BorderStrong;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => inner.TextSecondary;
        public ColorToken TextMuted => inner.TextMuted;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public ShadowSpec Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }

    // ---- With ------------------------------------------------------------------------------------

    /// <summary>A member of the theme the override left to the interface would answer the interface's
    /// default instead of the wrapped theme's: the loss <see cref="AppThemeExtensions.With"/> exists to prevent.</summary>
    [Fact]
    public void With_DeclaresEveryMemberOfTheTheme()
    {
        var overridden = Photon.With().GetType();
        var map = overridden.GetInterfaceMap(typeof(IAppTheme));
        map.TargetMethods.Where(method => method.DeclaringType != overridden).Select(method => method.Name)
            .Should().BeEmpty("the override forwards every member, the interface's defaults included");
    }

    [Fact]
    public void With_LaysTheSlotItIsGivenOverTheThemes_AndForwardsTheRest()
    {
        var theme = new EveryMemberTheme(Photon).With(button: new ButtonTheme { MinWidth = 88 });

        theme.Button!.MinWidth.Should().Be(88);
        theme.Button.Container.Should().BeSameAs(Photon.Button!.Container, "a member the given slot leaves null is the theme's");
        theme.Controls.Should().BeSameAs(Photon.Controls, "a slot it was not given is the wrapped theme's");
        theme.Sheet.Should().NotBeNull("a default the wrapped theme answers is forwarded, not the interface's");
        theme.Code(CodeTokenKind.Keyword).Should().Be(new EveryMemberTheme(Photon).Code(CodeTokenKind.Keyword));
        theme.Colors(Variant.Primary).Should().Be(Photon.Colors(Variant.Primary));
        theme.With(controls: new ControlsTheme()).Button!.MinWidth.Should().Be(88, "a With on the override keeps its slot");
    }

    /// <summary>The case that found it (#1472's review): a theme that overrides one member of a slot its
    /// design system fills keeps every other member, nested ladders included.</summary>
    [Fact]
    public void With_OneMember_KeepsEveryOtherTheDesignSystemSet()
    {
        var material = MaterialTheme.Instance;
        var theme = material.With(button: new ButtonTheme { MinWidth = 88 });

        theme.Button!.MinWidth.Should().Be(88);
        theme.Button.Container.Should().Be(material.Button!.Container, "the recipes are Material's, kind for kind");
        theme.Button.Controls.Should().Be(material.Button.Controls, "the button's own ladder is Material's, rung for rung");

        var taller = Photon.With(controls: new ControlsTheme
        {
            Height = new DensityLadder { Comfortable = new SizeLadder { Medium = 44 } },
        });
        taller.Controls!.Height!.Comfortable!.Medium.Should().Be(44);
        taller.Controls.Height.Comfortable.Small.Should().Be(Photon.Controls!.Height!.Comfortable!.Small, "a rung left null is the theme's");
        taller.Controls.Height.Compact.Should().Be(Photon.Controls.Height.Compact, "a side left null is the theme's");
        taller.Controls.Radius.Should().Be(Photon.Controls.Radius, "a ladder left null is the theme's");
    }

    /// <summary>
    /// Every slot record merges member by member: for each of its members, an override that names only that
    /// member wins it and keeps every other member of the record it is laid over. A member a record's
    /// <c>Merge</c> forgot would be dropped by every <c>With</c> that names any other one, and a record with
    /// no <c>Merge</c> could not be laid over a theme at all.
    /// </summary>
    [Fact]
    public void EverySlotRecord_MergesMemberByMember()
    {
        var records = new HashSet<Type>();
        void Collect(Type record)
        {
            if (!records.Add(record)) return;
            foreach (var member in SlotMembers(record))
                if (IsRecord(Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType))
                    Collect(member.PropertyType);
        }
        // The slots With takes (a parameter of a slot's type: the theme's own values are no slot), and every slot
        // record they hold.
        var slots = ThemeBridge.SlotProperties().Select(property => property.PropertyType).ToHashSet();
        foreach (var parameter in typeof(AppThemeExtensions).GetMethod(nameof(AppThemeExtensions.With))!.GetParameters().Skip(1)
                     .Where(parameter => slots.Contains(Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType)))
            Collect(Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType);
        records.Should().Contain([typeof(SizeLadder), typeof(DensityLadder), typeof(ControlsTheme), typeof(ButtonTheme),
            typeof(VariantStyles), typeof(PartStyle), typeof(PartDiff)]);

        var wrong = new List<string>();
        foreach (var record in records)
        {
            var merge = record.GetMethod("Merge", BindingFlags.Public | BindingFlags.Static, [record, record]);
            if (merge is null) { wrong.Add($"{record.Name} has no public static Merge({record.Name}?, {record.Name}?)"); continue; }

            var under = Populated(record, 1);
            if (merge.Invoke(null, [under, null]) != under) wrong.Add($"{record.Name}.Merge(under, null) is not under");
            if (merge.Invoke(null, [null, under]) != under) wrong.Add($"{record.Name}.Merge(null, over) is not over");
            foreach (var member in SlotMembers(record))
            {
                var over = Activator.CreateInstance(record)!;
                var named = member.GetValue(Populated(record, 2));
                member.SetValue(over, named);
                var merged = merge.Invoke(null, [under, over])!;
                if (!Equals(member.GetValue(merged), named)) wrong.Add($"{record.Name}.{member.Name}: the override's value does not win");
                foreach (var other in SlotMembers(record).Where(other => other != member))
                {
                    // The first of three rules that are more than member by member: a type rides the role it was written for, so a look
                    // that names a role drops the type under it (ContentStyle.Merge, #1577).
                    if (record == typeof(PartStyle) && member.Name == nameof(PartStyle.Role) && other.Name == nameof(PartStyle.Type)) continue;
                    // Corners stated outright ride the step of the scale the same way: a look, or a state's diff (#2569), that names
                    // a step drops the corners under it.
                    if ((record == typeof(PartStyle) || record == typeof(PartDiff))
                        && member.Name == nameof(PartStyle.Shape) && other.Name == nameof(PartStyle.CornerRadius))
                    {
                        if (other.GetValue(merged) is not null) wrong.Add($"{record.Name}.{other.Name}: kept over the step that is nearer");
                        continue;
                    }
                    // And in a table of kinds the nearest layer wins whole: a look stated for every variant is laid over what the
                    // layer beneath states for one, so that variant's member is the two of them and not the one beneath (#2568).
                    if (record == typeof(VariantStyles) && member.Name == nameof(VariantStyles.All))
                    {
                        if (!Equals(other.GetValue(merged), PartStyle.Merge((PartStyle?)other.GetValue(under), (PartStyle?)named)))
                            wrong.Add($"{record.Name}.{other.Name}: not laid under the All that is nearer");
                        continue;
                    }
                    if (!Equals(other.GetValue(merged), other.GetValue(under)))
                        wrong.Add($"{record.Name}.{other.Name}: dropped when {member.Name} is overridden");
                }
            }
        }

        wrong.Should().BeEmpty("a With that names one member keeps every other member of the slot it is laid over");
    }

    // ---- the ladder --------------------------------------------------------------------------------

    /// <summary>Photon's slot is the ladder rung for rung, which is what keeps every pin byte for byte.</summary>
    [Fact]
    public void PhotonsControlsSlot_IsTheLadder()
    {
        var controls = Photon.Controls!;
        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            foreach (var density in Enum.GetValues<Density>())
            {
                var side = density == Density.Compact ? 0 : 1;
                Rung(side == 0 ? controls.Height!.Compact : controls.Height!.Comfortable, size).Should().Be(Sizing.Height(size, density));
                Rung(side == 0 ? controls.PaddingX!.Compact : controls.PaddingX!.Comfortable, size).Should().Be(Sizing.PaddingX(size, density));
                Rung(side == 0 ? controls.LabelSize!.Compact : controls.LabelSize!.Comfortable, size).Should().Be(Sizing.LabelSize(size, density));
            }
            Rung(controls.Gap, size).Should().Be(Sizing.Gap(size));
            Rung(controls.Icon, size).Should().Be(Sizing.Icon(size));
            Rung(controls.Radius, size).Should().Be(Sizing.Radius(size));
        }
    }

    private static float? Rung(SizeLadder? ladder, SizeVariant size) => size switch
    {
        SizeVariant.Small => ladder?.Small,
        SizeVariant.Medium => ladder?.Medium,
        SizeVariant.Large => ladder?.Large,
        _ => ladder?.XLarge,
    };

    private static Space? Rung(SpaceLadder? ladder, SizeVariant size) => size switch
    {
        SizeVariant.Small => ladder?.Small,
        SizeVariant.Medium => ladder?.Medium,
        SizeVariant.Large => ladder?.Large,
        _ => ladder?.XLarge,
    };

    /// <summary>
    /// The controls that read the control height at their medium rung, and why the others that read it
    /// are not here. <see cref="EveryControlThatReadsTheHeight_IsMeasured"/> holds the table to the
    /// sources, so a control that starts reading the ladder joins it.
    /// </summary>
    internal static readonly Dictionary<string, Func<VisualNode>?> MediumControls = new(StringComparer.Ordinal)
    {
        ["Button"] = () => new Button("Continue"),
        ["IconButton"] = () => new IconButton(new Icon(Icons.Search), "Search"),
        ["TextInput"] = () => new TextInput("ana@example.com", _ => { }, title: "Email", size: SizeVariant.Medium),
        ["SegmentedControl"] = () => new SegmentedControl(["All", "Income"], 0, _ => { }),
        ["Stepper"] = () => new Stepper(2, _ => { }),
        ["Select"] = () => new Select(["Lisbon", "Porto"], 0, _ => { }),
        ["SearchField"] = () => new SearchField("harbour", _ => { }),
        ["TimePicker"] = () => new TimePicker(new TimeOnly(9, 30), _ => { }),
        // The rows of every menu, the Menu's and the ContextMenu's, which only an open menu shows (#1531).
        ["MenuPanel"] = null,
        // Its small rung, which a chip always is.
        ["Chip"] = null,
        // Its small rung too, the height of every row of a tree (#1530).
        ["TreeView"] = null,
    };

    [Fact]
    public void EveryControlThatReadsTheHeight_IsMeasured()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Directory.Build.props"))) dir = dir.Parent;
        var components = Path.Combine(dir!.FullName, "src", "eQuantic.UI.Components");
        var readers = Directory.EnumerateFiles(components, "*.cs")
            .Where(file => !file.EndsWith("ControlMetrics.cs", StringComparison.Ordinal)
                && File.ReadAllText(file).Contains("ControlMetrics.Height(", StringComparison.Ordinal))
            .Select(Path.GetFileNameWithoutExtension);

        readers.Should().BeEquivalentTo(MediumControls.Keys, "a control that reads the height is measured below, or says why not");
    }

    /// <summary>A theme that changes the medium height changes every medium control, on both densities.</summary>
    [Theory]
    [InlineData(Density.Comfortable, 52)]
    [InlineData(Density.Compact, 44)]
    public void AThemeThatChangesTheMediumHeight_ChangesEveryMediumControl_OnTheWeb(Density density, int height)
    {
        var taller = Photon.With(controls: Photon.Controls! with
        {
            Height = new DensityLadder { Comfortable = new SizeLadder { Medium = 52 }, Compact = new SizeLadder { Medium = 44 } },
        });

        var unchanged = new List<string>();
        foreach (var (name, build) in MediumControls)
        {
            if (build is null) continue;
            var css = Css(build(), taller, density);
            if (!css.Contains($"height:{height}px", StringComparison.Ordinal)) unchanged.Add(name);
            Css(build(), Photon, density).Should().NotContain($"height:{height}px", $"{name} is not that tall under Photon");
        }

        unchanged.Should().BeEmpty("every medium control reads the theme's height");
    }

    /// <summary>
    /// An icon refuses what is no size, and a slot that named one would put every button with an icon behind its
    /// boundary's fallback, which a gallery of buttons without icons never shows. Every shipped theme, every size, with
    /// an icon.
    /// </summary>
    [Fact]
    public void AButtonWithAnIcon_BuildsUnderEveryShippedTheme()
    {
        foreach (var theme in new IAppTheme[] { Photon, eQuantic.UI.Material.MaterialTheme.Instance })
            foreach (var size in Enum.GetValues<SizeVariant>())
            {
                var html = HtmlRenderer.RenderNode(WebRealizer.Lower(new Button("Search", size: size, leading: new Icon(Icons.Search)), theme).Render());
                html.Should().NotContain("could not be displayed", $"{theme.GetType().Name} at {size}")
                    .And.NotContain("failed to render", $"{theme.GetType().Name} at {size}");
            }
    }

    // ---- a colour that is one of the theme's roles ------------------------------------------------

    /// <summary>
    /// A slot colour equal to one of the theme's roles is a copy of it, and a copy freezes: a theme built
    /// from this one that changes the role (a decorator, or the browser's spread of it) keeps the copy, so
    /// the control would not follow. The SDK's themes leave such a colour null and the control reads the
    /// role itself. Every slot <see cref="AppThemeExtensions.With"/> takes, every colour member of it.
    /// </summary>
    [Fact]
    public void NoShippedThemesSlot_CopiesOneOfItsRoles()
    {
        foreach (var theme in new IAppTheme[] { Photon, MaterialTheme.Instance })
            RoleCopies(theme).Should().BeEmpty($"{theme.GetType().Name} leaves a role's colour to the control that reads it");

        RoleCopies(Photon.With(navigation: new NavigationTheme { InactiveColor = Photon.TextMuted }))
            .Should().Contain("Navigation.InactiveColor = TextMuted", "the instrument finds a copy where there is one");
    }

    /// <summary>
    /// What the rule buys, measured: a theme that recolours a role recolours each control that reads it
    /// through a slot Photon leaves null, the Button's and the navigation and collection families' alike.
    /// </summary>
    [Fact]
    public void ARecolouredRole_RecoloursTheControlsThatReadIt()
    {
        var green = new ColorToken(Color.FromRgb(0x12, 0xAB, 0x34));
        var recoloured = new RecolouredTheme(Photon, green);
        var controls = new Dictionary<string, Func<VisualNode>>
        {
            ["Button, the outline's role"] = () => new Button("Go", Variant.Outline),
            ["Tabs, Navigation.InactiveColor"] = () => new Tabs(["One", "Two"], 0),
            ["ListItem, List.SubtitleColor"] = () => new ListItem("Title", "Subtitle"),
            ["Table, Table.TableHeaderColor"] = () => new Table(["Name"], [["Ada"]]),
            ["EmptyState, Badge.WellIconColor"] = () => new EmptyState(new Icon(Icons.Search), "Nothing here", "Try again"),
            ["Calendar, Calendar.WeekdayColor"] = () => new Calendar(new DateOnly(2026, 11, 12)),
            ["Markdown, Markdown.MarkerColor"] = () => new Markdown("- one"),
        };

        var unchanged = new List<string>();
        foreach (var (name, build) in controls)
        {
            if (!Lowered(build(), recoloured).Contains("#12ab34", StringComparison.Ordinal)) unchanged.Add(name);
            Lowered(build(), Photon).Should().NotContain("#12ab34", $"{name} is not green under Photon");
        }

        unchanged.Should().BeEmpty("a control reads the role its slot leaves null");

        // The case the apps measured are: a theme that answers no Button slot and has a palette of its own. The SDK's own
        // recipes are drawn from it, so its primary is the button's fill and nothing of Photon's colours shows.
        var own = new OwnPaletteTheme(Photon, new VariantColors(green, new ColorToken(Color.White), green, green, green));
        ((IAppTheme)own).Button.Should().BeNull("this theme answers no Button slot");
        Lowered(new Button("Go"), own).Should().Contain("#12ab34", "the button is drawn from the theme's own primary");
        Lowered(new Button("Go"), Photon).Should().NotContain("#12ab34");

        // The copy the rule removes, put back: the tab keeps the copy and no longer follows its role.
        var copied = new RecolouredTheme(Photon.With(navigation: new NavigationTheme { InactiveColor = Photon.TextMuted }), green);
        Lowered(new Tabs(["One", "Two"], 0), copied).Should().NotContain("#12ab34", "a slot holding a copy of the role freezes it");
    }

    /// <summary>Each colour member of each slot that is one of the theme's roles, as <c>Slot.Member = Role</c>: a
    /// <see cref="ColorToken"/> that is one, or a <see cref="ThemeColor"/> that states one as a literal, alone or in a
    /// <see cref="ThemeBrush"/> (a recipe that names the role is the rule's answer, and is no copy), in every record a slot
    /// holds and every part look and table of them.</summary>
    private static List<string> RoleCopies(IAppTheme theme)
    {
        var roles = typeof(IAppTheme).GetProperties()
            .Where(role => role.PropertyType == typeof(ColorToken))
            .Select(role => (role.Name, Colour: (ColorToken)role.GetValue(theme)!))
            .ToList();
        var slotTypes = SlotParameters().Select(parameter => Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType)
            .ToHashSet();
        var copies = new List<string>();
        foreach (var slot in typeof(IAppTheme).GetProperties().Where(slot => slotTypes.Contains(slot.PropertyType)))
            Walk(slot.Name, slot.GetValue(theme));
        return copies;

        void Walk(string path, object? record)
        {
            if (record is null) return;
            foreach (var member in record.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var value = member.GetValue(record);
                IReadOnlyList<ColorToken> literals = value switch
                {
                    ColorToken token => [token],
                    ThemeColor color => Literals(color),
                    ThemeBrush brush => [.. brush.Colors.SelectMany(Literals)],
                    _ => [],
                };
                foreach (var colour in literals)
                    copies.AddRange(roles.Where(role => role.Colour.Equals(colour)).Select(role => $"{path}.{member.Name} = {role.Name}"));
                if (literals.Count == 0 && member.PropertyType is { IsClass: true } nested && nested.Assembly == typeof(IAppTheme).Assembly
                         && nested.Name != nameof(FontFamily) && !typeof(System.Collections.IEnumerable).IsAssignableFrom(nested))
                    Walk($"{path}.{member.Name}", value);
            }
        }
    }

    /// <summary>The literal a colour of a look states, when it states one and lays it over nothing.</summary>
    private static IReadOnlyList<ColorToken> Literals(ThemeColor color) =>
        color is { Token: { } token, Under: null } ? [token] : [];

    private static string Lowered(VisualNode node, IAppTheme theme)
    {
        var sink = new StyleSink();
        var html = HtmlRenderer.RenderNode(WebRealizer.Lower(node, theme, TypeScale.None, sink, Density.Comfortable).Render());
        return html + sink.Css;
    }

    private static string Css(VisualNode node, IAppTheme theme, Density density)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(node, theme, TypeScale.None, sink, density).Render();
        return sink.Css;
    }

    // ---- a theme that recolours its roles ----------------------------------------------------------

    /// <summary>The wrapped theme with three roles recoloured (TextMuted, TextSecondary and BorderStrong),
    /// and every slot forwarded, so a control reads the role only where the slot leaves it null.</summary>
    private sealed class RecolouredTheme(IAppTheme inner, ColorToken colour) : IAppTheme
    {
        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => colour;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => colour;
        public ColorToken TextMuted => colour;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public ColorToken? OnSelection => inner.OnSelection;
        public FontFamily? MonoFamily => inner.MonoFamily;
        public FontFamily? TextFamily => inner.TextFamily;
        public SheetTheme? Sheet => inner.Sheet;
        public ControlsTheme? Controls => inner.Controls;
        public ButtonTheme? Button => inner.Button;
        public IconButtonTheme? IconButton => inner.IconButton;
        public InputTheme? Input => inner.Input;
        public SelectionControlsTheme? SelectionControls => inner.SelectionControls;
        public SegmentedTheme? Segmented => inner.Segmented;
        public ChipTheme? Chip => inner.Chip;
        public ModalTheme? Modal => inner.Modal;
        public MenuTheme? Menu => inner.Menu;
        public NoticeTheme? Notice => inner.Notice;
        public ProgressTheme? Progress => inner.Progress;
        public CardTheme? Card => inner.Card;
        public NavigationTheme? Navigation => inner.Navigation;
        public ListTheme? List => inner.List;
        public TableTheme? Table => inner.Table;
        public BadgeTheme? Badge => inner.Badge;
        public CalendarTheme? Calendar => inner.Calendar;
        public MarkdownTheme? Markdown => inner.Markdown;
        public SortableTheme? Sortable => inner.Sortable;
        public ColorToken Code(CodeTokenKind kind) => inner.Code(kind);
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public ShadowSpec Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }

    /// <summary>A theme the way an app writes one: the whole contract and a palette of its own, no slot. The wrapped theme's
    /// type scale, elevations and shape scale, and the colours of every role but the primary variant.</summary>
    private sealed class OwnPaletteTheme(IAppTheme inner, VariantColors primary) : IAppTheme
    {
        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => inner.BorderStrong;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => inner.TextSecondary;
        public ColorToken TextMuted => inner.TextMuted;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => variant == Variant.Primary ? primary : inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public ShadowSpec Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }

    // ---- a theme that answers every member ---------------------------------------------------------

    /// <summary>A record of an app's own, carried in a theme's values.</summary>
    private sealed record BrandInks(ColorToken Forest);

    /// <summary>The wrapped theme, with every optional member answered: a face, the selected text's
    /// colour, a spreadsheet slot and a code palette of its own.</summary>
    private sealed class EveryMemberTheme(IAppTheme inner) : IAppTheme
    {
        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => inner.BorderStrong;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => inner.TextSecondary;
        public ColorToken TextMuted => inner.TextMuted;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public ColorToken? OnSelection => new(Color.White);
        public FontFamily? MonoFamily => new("JetBrains Mono");
        public FontFamily? TextFamily => new("Inter");
        public SheetTheme? Sheet => new() { Gridline = new ColorToken(Color.Black) };
        public ControlsTheme? Controls => inner.Controls;
        public ButtonTheme? Button => inner.Button;
        public IconButtonTheme? IconButton => inner.IconButton;
        public InputTheme? Input => inner.Input;
        public SelectionControlsTheme? SelectionControls => inner.SelectionControls;
        public SegmentedTheme? Segmented => inner.Segmented;
        public ChipTheme? Chip => inner.Chip;
        public ModalTheme? Modal => inner.Modal;
        public MenuTheme? Menu => inner.Menu;
        public NoticeTheme? Notice => inner.Notice;
        public ProgressTheme? Progress => inner.Progress;
        public CardTheme? Card => inner.Card;
        public NavigationTheme? Navigation => inner.Navigation;
        public ListTheme? List => inner.List;
        public TableTheme? Table => inner.Table;
        public BadgeTheme? Badge => inner.Badge;
        public CalendarTheme? Calendar => inner.Calendar;
        public MarkdownTheme? Markdown => inner.Markdown;
        // PhotonTheme sets no look of a carried item (#1602), so this theme answers one to be carried across.
        public SortableTheme? Sortable => new() { LiftedOpacity = 0.25f, CopyElevation = 5 };
        // The bridge sends a scale only where it is not the default one, so this theme states another to see it cross.
        public SpaceScale Spacing => SpaceScale.OnGrid(6);
        // PhotonTheme carries no record of its own (#2464), so this theme carries one to be carried across.
        public ThemeValues Values { get; } = ThemeValues.Of(new BrandInks(new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B))));
        public ColorToken Code(CodeTokenKind kind) => new(Color.FromRgb(0x11, 0x22, (byte)kind));
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public ShadowSpec Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }
}
