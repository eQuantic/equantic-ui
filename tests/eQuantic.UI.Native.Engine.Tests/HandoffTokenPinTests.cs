using System.Globalization;
using System.Text.Json;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The design system and the implementation, compared. Every number in
/// <c>docs/design/tokens.json</c> is read and checked against the value the SDK actually returns.
///
/// <para>
/// The handoff used to live in Claude Design and reach this repo as an audit DOCUMENT, so the two
/// drifted in both directions at once and nothing could say which side was right — a token export
/// nobody compared, and rows that go stale the moment either side moves. Two of those rows were
/// already stale when this was written, and a third had me about to "correct" five files in the
/// wrong direction.
/// </para>
///
/// <para>
/// So the alignment is a TEST. A correction flows either way — the code moves when the design is
/// right, the token file moves when the implementation is — but it cannot be FORGOTTEN, and it
/// cannot be half-done: this fails with the name of every token that differs, not with the first.
/// </para>
///
/// <para>
/// <see cref="DesignTokenTests"/> is the sibling and stays: it recomputes the WCAG claims rather
/// than comparing values, which is the half no token file can check itself.
/// </para>
/// </summary>
public class HandoffTokenPinTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly JsonElement Handoff = Load();

    private static JsonElement Load()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !File.Exists(Path.Combine(here.FullName, "docs", "design", "tokens.json")))
            here = here.Parent;

        here.Should().NotBeNull("the token export is the subject of this suite — a missing file is a "
            + "failure, never an empty pass");
        return JsonDocument.Parse(
            File.ReadAllText(Path.Combine(here!.FullName, "docs", "design", "tokens.json"))).RootElement;
    }

    // ---- reading the two sides in the same units ------------------------------------------------

    /// <summary>
    /// A handoff colour, as bytes. It writes <c>#RRGGBB</c> and <c>rgba(r,g,b,a)</c> with a decimal
    /// alpha, and the SDK holds bytes — so both are parsed rather than formatted and string-compared,
    /// which would fail on <c>0.55</c> against <c>140/255</c> for no reason.
    /// </summary>
    private static (int R, int G, int B, int A) Parse(string value)
    {
        var text = value.Trim();
        if (text.StartsWith('#'))
            return (Convert.ToInt32(text[1..3], 16), Convert.ToInt32(text[3..5], 16),
                Convert.ToInt32(text[5..7], 16), 255);

        var parts = text[(text.IndexOf('(') + 1)..text.IndexOf(')')].Split(',');
        var alpha = parts.Length > 3
            ? (int)Math.Round(double.Parse(parts[3], CultureInfo.InvariantCulture) * 255)
            : 255;
        return (int.Parse(parts[0].Trim()), int.Parse(parts[1].Trim()), int.Parse(parts[2].Trim()), alpha);
    }

    /// <summary>The alpha byte and a decimal alpha never round-trip exactly; one step apart is the
    /// same colour, two is a different one.</summary>
    private static bool Same(Color sdk, string handoff)
    {
        var (r, g, b, a) = Parse(handoff);
        return sdk.R == r && sdk.G == g && sdk.B == b && Math.Abs(sdk.A - a) <= 1;
    }

    private static float Number(JsonElement e) => e.ValueKind == JsonValueKind.String
        ? float.Parse(e.GetString()!.Replace("px", "").Replace("ms", "").Trim(), CultureInfo.InvariantCulture)
        : e.GetSingle();

    private readonly List<string> _differed = [];
    private readonly HashSet<string> _consumed = [];
    private readonly List<string> _unpublished = [];

    /// <summary>
    /// The handoff's value for a key the SDK HAS, or a recorded miss. The pin was one-way without
    /// this: it asserted every handoff leaf got compared, so deleting `space.s1` from `tokens.json`
    /// made the read skip and every remaining leaf settle cleanly. A token removed from the design
    /// system is a divergence in the other direction, and it has to fail too.
    /// </summary>
    private bool Published(JsonElement parent, string key, string path, out JsonElement want)
    {
        if (parent.TryGetProperty(key, out want) && want.ValueKind is JsonValueKind.Number
            or JsonValueKind.Object or JsonValueKind.Array)
            return true;
        _unpublished.Add(path);
        return false;
    }

    private void Colour(string name, ColorToken token, JsonElement pair)
    {
        foreach (var (mode, colour) in new[] { ("light", token.Light), ("dark", token.Dark) })
        {
            if (!pair.TryGetProperty(mode, out var want)) continue;
            _consumed.Add($"{name}.{mode}");
            if (!Same(colour, want.GetString()!))
                _differed.Add($"{name}.{mode}: handoff {want.GetString()} · sdk "
                    + $"rgba({colour.R},{colour.G},{colour.B},{colour.A})");
        }
    }

    /// <summary>
    /// An opacity, in the unit each side holds it in: a BYTE here, a decimal there. Compared as
    /// bytes with the same one-step tolerance colours use — an alpha of 26 IS 0.1, and asking for
    /// four decimal places of agreement between the two would report a difference that is not one.
    /// </summary>
    private void Alpha(string name, byte sdk, JsonElement want)
    {
        _consumed.Add(name);
        var expected = (int)Math.Round(Number(want) * 255);
        if (Math.Abs(sdk - expected) > 1)
            _differed.Add($"{name}: handoff {Number(want)} ({expected}/255) · sdk {sdk}/255");
    }

    private void Value(string name, float sdk, JsonElement want)
    {
        _consumed.Add(name);
        var expected = Number(want);
        if (Math.Abs(expected - sdk) > 0.0001f)
            _differed.Add($"{name}: handoff {expected} · sdk {sdk}");
    }

    /// <summary>
    /// Keys that carry PROSE or a cross-reference rather than a value the SDK can be asked for —
    /// the only way a handoff number is allowed to go uncompared, and it has to be spelled out.
    /// </summary>
    private static readonly HashSet<string> Prose =
    [
        "note", "api", "rules", "derivesFrom", "addedBy", "mechanism", "derivation", "sdkStatus",
        "enum", "source", "status", "use", "curve", "type", "constant", "durationRung", "notes",
        "compactValuesSource", "openQuestion", "unit", "atlasWhitelist", "bundled", "license",
        "features", "alphaNote", "colorLight", "colorDark", "perCorner", "exitFor", "springRequest",
        "verifiedBy", "name", "version", "layer", "namespace", "colorApi", "modeFree", "$schema",
        "contrast", "contrastOnSurface", "contrastOnBackground", "level", "ios", "android",
        "mobile", "web", "values", "gutter", "shapeScale",
    ];

    /// <summary>
    /// Every leaf under <paramref name="element"/> that IS a value: a number, or a light/dark pair.
    /// Walking the schema is what turns this suite from a sample into a comparison — a
    /// <c>TryGetProperty</c> that finds nothing used to skip in silence, so removing a field from
    /// the handoff, or forgetting a column, left the pin green.
    /// </summary>
    private static IEnumerable<string> Leaves(JsonElement element, string path)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Number:
                yield return path;
                break;

            case JsonValueKind.Object when element.TryGetProperty("light", out var light)
                && light.ValueKind == JsonValueKind.String:
                yield return $"{path}.light";
                if (element.TryGetProperty("dark", out _)) yield return $"{path}.dark";
                break;

            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (Prose.Contains(property.Name)) continue;
                    foreach (var leaf in Leaves(property.Value, $"{path}.{property.Name}"))
                        yield return leaf;
                }
                break;

            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in element.EnumerateArray())
                    foreach (var leaf in Leaves(item, $"{path}[{index++}]"))
                        yield return leaf;
                break;
        }
    }

    /// <summary>
    /// Two assertions, and the FIRST is the one that makes this a pin rather than a sample: every
    /// value the handoff publishes under this section was actually compared. A lower bound would
    /// pass a section that quietly stopped reading half its columns.
    /// </summary>
    private void Settle(JsonElement section, string path)
    {
        var uncompared = Leaves(section, path).Where(leaf => !_consumed.Contains(leaf)).ToArray();

        uncompared.Should().BeEmpty(
            "the handoff publishes these and nothing asked the SDK about them — compare them, or "
            + $"name the key as prose:{Environment.NewLine}  "
            + string.Join(Environment.NewLine + "  ", uncompared) + Environment.NewLine);

        // …and the other direction. A one-way pin misses a token DELETED from the design system,
        // because a read that finds nothing looks exactly like a section that ended.
        _unpublished.Should().BeEmpty(
            "the SDK has these and the handoff no longer publishes them — a token removed from the "
            + $"design system is a divergence too:{Environment.NewLine}  "
            + string.Join(Environment.NewLine + "  ", _unpublished) + Environment.NewLine);

        // The whole list, not "at least one item". A pin that names one divergence at a time turns a
        // ten-minute reconciliation into ten runs, and the point of comparing a machine-readable
        // export is that it can say everything it knows in one go.
        _differed.Should().BeEmpty(
            $"the design system and the implementation must agree — move whichever side is wrong:"
            + $"{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", _differed)}"
            + $"{Environment.NewLine}");
    }

    // ---- colour ----------------------------------------------------------------------------------

    [Fact]
    public void Surfaces()
    {
        var surface = Handoff.GetProperty("color").GetProperty("surface");
        foreach (var (name, token) in new (string, ColorToken)[] {
            ("background", Theme.Background), ("surface", Theme.Surface),
            ("surfaceSubtle", Theme.SurfaceSubtle), ("surfaceHighlight", Theme.SurfaceHighlight),
            ("border", Theme.Border), ("borderStrong", Theme.BorderStrong) })
            Colour($"surface.{name}", token, surface.GetProperty(name));

        Settle(surface, "surface");
    }

    [Fact]
    public void TextTiers()
    {
        var text = Handoff.GetProperty("color").GetProperty("text");
        foreach (var (name, token) in new (string, ColorToken)[] {
            ("primary", Theme.TextPrimary), ("secondary", Theme.TextSecondary),
            ("muted", Theme.TextMuted), ("inverse", Theme.TextInverse) })
            Colour($"text.{name}", token, text.GetProperty(name));

        Settle(text, "text");
    }

    [Fact]
    public void Utility()
    {
        var utility = Handoff.GetProperty("color").GetProperty("utility");
        foreach (var (name, token) in new (string, ColorToken)[] {
            ("focusRing", Theme.FocusRing), ("linkColor", Theme.LinkColor), ("scrim", Theme.Scrim) })
            Colour($"utility.{name}", token, utility.GetProperty(name));

        Settle(utility, "utility");
    }

    /// <summary>
    /// The five-tuple per variant. Outline and Ghost carry a <c>derivesFrom</c> sentence instead of
    /// values and are checked by the rule they state, not by transcription; Link lists only the two
    /// slots it uses, which the handoff's own colour rules call the audited exception.
    /// </summary>
    [Fact]
    public void Variants()
    {
        var variants = Handoff.GetProperty("color").GetProperty("variant");
        foreach (var variant in Enum.GetValues<Variant>())
        {
            var name = char.ToLowerInvariant(variant.ToString()[0]) + variant.ToString()[1..];
            if (!Published(variants, name, $"variant.{name}", out var want)) continue;

            var colors = Theme.Colors(variant);
            foreach (var (slot, token) in new (string, ColorToken)[] {
                ("base", colors.Base), ("onBase", colors.OnBase), ("pressed", colors.Pressed),
                ("subtle", colors.Subtle), ("onSubtle", colors.OnSubtle) })
                if (want.TryGetProperty(slot, out var pair) && pair.ValueKind == JsonValueKind.Object)
                    Colour($"variant.{name}.{slot}", token, pair);
        }

        Settle(variants, "variant");
    }

    /// <summary>
    /// The palette at <see cref="ContrastLevel.More"/>, from <c>color.more</c>. Both ways, like every
    /// section: each pair the handoff lists is compared with the token's More legs, and each token the
    /// SDK steps up at More has to be listed there, or the design system would not know the SDK
    /// paints a colour it never specified. A token absent from both paints its Standard pair.
    /// </summary>
    [Fact]
    public void More()
    {
        var more = Handoff.GetProperty("color").GetProperty("more");
        var tokens = new List<(string Section, string Key, ColorToken Token)>
        {
            ("text", "primary", Theme.TextPrimary), ("text", "secondary", Theme.TextSecondary),
            ("text", "muted", Theme.TextMuted), ("text", "inverse", Theme.TextInverse),
            ("surface", "background", Theme.Background), ("surface", "surface", Theme.Surface),
            ("surface", "surfaceSubtle", Theme.SurfaceSubtle), ("surface", "surfaceHighlight", Theme.SurfaceHighlight),
            ("surface", "border", Theme.Border), ("surface", "borderStrong", Theme.BorderStrong),
            ("utility", "focusRing", Theme.FocusRing), ("utility", "linkColor", Theme.LinkColor),
            ("utility", "scrim", Theme.Scrim),
        };
        foreach (var variant in new[] { Variant.Primary, Variant.Secondary, Variant.Destructive, Variant.Success,
                     Variant.Warning, Variant.Info, Variant.Link })
        {
            var name = char.ToLowerInvariant(variant.ToString()[0]) + variant.ToString()[1..];
            var colors = Theme.Colors(variant);
            foreach (var (slot, token) in new (string, ColorToken)[] {
                ("base", colors.Base), ("onBase", colors.OnBase), ("pressed", colors.Pressed),
                ("subtle", colors.Subtle), ("onSubtle", colors.OnSubtle) })
                tokens.Add(($"variant.{name}", slot, token));
        }

        foreach (var (section, key, token) in tokens)
        {
            var path = $"more.{section}.{key}";
            var listed = section.Split('.').Aggregate((JsonElement?)more, (at, part) =>
                at is { } here && here.TryGetProperty(part, out var next) ? next : null);
            if (listed is { } group && group.TryGetProperty(key, out var pair))
            {
                foreach (var (leg, colour) in new[] { ("light", token.MoreLight), ("dark", token.MoreDark) })
                {
                    if (!pair.TryGetProperty(leg, out var want)) continue;
                    _consumed.Add($"{path}.{leg}");
                    if (!Same(colour, want.GetString()!))
                        _differed.Add($"{path}.{leg}: handoff {want.GetString()} · sdk "
                            + $"rgba({colour.R},{colour.G},{colour.B},{colour.A})");
                }
            }
            else if (token.DiffersAtMore)
            {
                _differed.Add($"{path}: the SDK steps it up at More and the handoff lists no More pair for it");
            }

            if (token.DiffersAtMedium)
                _differed.Add($"{path}: the SDK gives it a Medium pair that is not its More pair, and the handoff defines no middle level");
        }

        Settle(more, "more");
    }

    // ---- scales ----------------------------------------------------------------------------------

    [Fact]
    public void Space()
    {
        var space = Handoff.GetProperty("space");
        foreach (var (name, value) in new (string, float)[] {
            ("s1", Primitives.Space.S1), ("s2", Primitives.Space.S2), ("s3", Primitives.Space.S3),
            ("s4", Primitives.Space.S4), ("s5", Primitives.Space.S5), ("s6", Primitives.Space.S6),
            ("s8", Primitives.Space.S8), ("s10", Primitives.Space.S10),
            ("s12", Primitives.Space.S12), ("s16", Primitives.Space.S16) })
            if (Published(space, name, $"space.{name}", out var want))
                Value($"space.{name}", value, want);

        Settle(space, "space");
    }

    [Fact]
    public void Fields()
    {
        var section = Handoff.GetProperty("field");
        var field = InputTheme.Default;
        var container = field.Rest!.Container!;
        var picker = field.Picker!;
        var search = field.Search!.Rest!.Container!;
        var picked = section.GetProperty("picker");
        foreach (var (parent, name, path, value) in new (JsonElement, string, string, float)[] {
            (section, "paddingX", "field.paddingX", container.Padding!.Value.Start),
            (section, "gap", "field.gap", field.Gap!.Value),
            (section, "labelGap", "field.labelGap", field.LabelGap!.Value),
            (section, "supportingGap", "field.supportingGap", field.SupportingGap!.Value),
            (section, "cutoutPadding", "field.cutoutPadding", field.CutoutPadding!.Value),
            (section, "border", "field.border", container.Border!.Value.Top.Width),
            (section, "focusBorder", "field.focusBorder", container.Focus!.Border!.Value.Top.Width),
            (section, "panelElevation", "field.panelElevation", field.PanelElevation!.Value),
            (picked, "paddingX", "field.picker.paddingX", picker.Rest!.Container!.Padding!.Value.Start),
            (picked, "gap", "field.picker.gap", picker.Gap!.Value),
            (picked, "disabledOpacity", "field.picker.disabledOpacity", picker.Rest.Container.Disabled!.Opacity!.Value),
            (section.GetProperty("search"), "border", "field.search.border", search.Border!.Value.Top.Width) })
            if (Published(parent, name, path, out var want))
                Value(path, value, want);

        Settle(section, "field");
    }

    [Fact]
    public void RadiusAndShape()
    {
        var radius = Handoff.GetProperty("radius");
        foreach (var (name, value) in new (string, float)[] {
            ("xs", Primitives.Radius.Xs), ("sm", Primitives.Radius.Sm), ("md", Primitives.Radius.Md),
            ("lg", Primitives.Radius.Lg), ("xl", Primitives.Radius.Xl), ("full", Primitives.Radius.Full) })
            if (Published(radius, name, $"radius.{name}", out var want))
                Value($"radius.{name}", value, want);

        var shape = Handoff.GetProperty("shapeScale");
        foreach (var scale in Enum.GetValues<ShapeScale>())
        {
            var name = char.ToLowerInvariant(scale.ToString()[0]) + scale.ToString()[1..];
            if (Published(shape, name, $"shapeScale.{name}", out var want))
                Value($"shapeScale.{name}", Theme.Shape(scale), want);
        }

        Settle(Handoff.GetProperty("radius"), "radius");
    }

    [Fact]
    public void TypeRoles()
    {
        var roles = Handoff.GetProperty("typography").GetProperty("roles");
        foreach (var role in Enum.GetValues<TypeRole>())
        {
            var name = char.ToLowerInvariant(role.ToString()[0]) + role.ToString()[1..];
            roles.TryGetProperty(name, out var want).Should().BeTrue(
                $"the handoff names every role the SDK has, and {role} is one of them");

            var style = Theme.Type(role);
            Value($"role.{name}.size", style.Size, want.GetProperty("size"));
            Value($"role.{name}.lineHeight", style.LineHeight, want.GetProperty("lineHeight"));
            Value($"role.{name}.weight", (int)style.Weight, want.GetProperty("weight"));
            Value($"role.{name}.tracking", style.Tracking, want.GetProperty("tracking"));
            style.Scaling.Kind.Should().Be(TypeScalingKind.Linear, $"the handoff states {name} by a growth and a ceiling");
            Value($"role.{name}.growth", style.Scaling.Growth, want.GetProperty("growth"));
            Value($"role.{name}.clamp", style.Scaling.Ceiling!.Value, want.GetProperty("clamp"));
        }

        Settle(roles, "role");
    }

    [Fact]
    public void IconsTouchAndOpacity()
    {
        var icon = Handoff.GetProperty("icon");
        foreach (var (name, value) in new (string, float)[] {
            ("sm", IconSize.Sm), ("dense", IconSize.Dense), ("md", IconSize.Md), ("lg", IconSize.Lg) })
            if (Published(icon, name, $"icon.{name}", out var want))
                Value($"icon.{name}", value, want);

        Value("touch.minTarget", Touch.MinTarget, Handoff.GetProperty("touch").GetProperty("minTarget"));
        Value("touch.minPointerTarget", Touch.MinPointerTarget,
            Handoff.GetProperty("touch").GetProperty("minPointerTarget"));
        Value("touch.pressCancelSlop", Touch.PressCancelSlop,
            Handoff.GetProperty("touch").GetProperty("pressCancelSlop"));
        Value("disabledOpacity", Theme.DisabledOpacity, Handoff.GetProperty("disabledOpacity"));

        Settle(icon, "icon");
    }

    [Fact]
    public void SegmentedControlAndStepper()
    {
        var segmented = Handoff.GetProperty("segmented");
        var slot = Theme.Segmented!;
        var stepper = slot.Stepper!;
        static ColorRole Role(JsonElement name) => Enum.Parse<ColorRole>(name.GetString()!);
        static void Fill(PartStyle part, JsonElement name) => part.Background.Should().Be((ThemeBrush)Role(name));
        static void Ink(ThemeColor? ink, JsonElement name) => ink.Should().Be((ThemeColor)Role(name));

        slot.Overflow.Should().Be(Enum.Parse<SegmentedOverflow>(segmented.GetProperty("overflow").GetString()!, ignoreCase: true));
        Value("segmented.gap", slot.Gap!.Value, segmented.GetProperty("gap"));

        var track = segmented.GetProperty("track");
        Value("segmented.track.padding", slot.Track!.Padding!.Value.Start, track.GetProperty("padding"));
        slot.Track.Padding.Should().Be(EdgeInsets.All(slot.Track.Padding!.Value.Start));
        Fill(slot.Track, track.GetProperty("fill"));

        var segment = segmented.GetProperty("segment");
        Ink(slot.Segment!.Foreground, segment.GetProperty("ink"));
        var channels = segment.GetProperty("transition").EnumerateArray()
            .Aggregate(StyleChannels.None, (all, name) => all | Enum.Parse<StyleChannels>(name.GetString()!, ignoreCase: true));
        segment.GetProperty("motion").GetString().Should().Be("press");
        slot.Segment.Transition.Should().Be(TransitionSpec.Of(channels, Primitives.Motion.Press));

        var selected = segmented.GetProperty("selected");
        Fill(slot.Selected!, selected.GetProperty("fill"));
        Ink(slot.Selected!.Foreground, selected.GetProperty("ink"));
        Value("segmented.selected.elevation", slot.Selected.Elevation!.Value, selected.GetProperty("elevation"));

        var step = segmented.GetProperty("stepper");
        Fill(stepper.Container!, step.GetProperty("fill"));
        var outline = step.GetProperty("outline");
        stepper.Container!.Border.Should().Be(new ThemeBorder(Number(outline.GetProperty("width")), Role(outline.GetProperty("color"))));
        _consumed.Add("segmented.stepper.outline.width");
        stepper.Button!.IconSize.Should().Be(IconSize.Dense);
        step.GetProperty("icon").GetString().Should().Be("dense");
        Ink(stepper.Button.Foreground, step.GetProperty("ink"));
        Ink(stepper.Value!.Foreground, step.GetProperty("ink"));
        Ink(stepper.Button.Disabled!.Foreground, step.GetProperty("disabledInk"));
        Ink(stepper.Value.Disabled!.Foreground, step.GetProperty("disabledInk"));

        Settle(segmented, "segmented");
    }

    [Fact]
    public void Elevation()
    {
        var levels = Handoff.GetProperty("elevation").GetProperty("levels");
        foreach (var want in levels.EnumerateArray())
        {
            var level = want.GetProperty("level").GetInt32();
            // Level 0 casts nothing, which the handoff states as zeros.
            var spec = Theme.Elevation(level) is { Count: > 0 } list ? list.Single() : default;
            Value($"elevation[{level}].offsetY", spec.OffsetY, want.GetProperty("offsetY"));
            Value($"elevation[{level}].blur", spec.Blur, want.GetProperty("blur"));
            Value($"elevation[{level}].spread", spec.Spread, want.GetProperty("spread"));
            // The ALPHAS, which the schema walk caught the moment it replaced a lower bound: the
            // shadow colour is one token whose two legs carry the light and dark opacity, and a
            // drift in either is a different shadow on one mode only.
            Alpha($"elevation[{level}].alphaLight", spec.Color.Light.A, want.GetProperty("alphaLight"));
            Alpha($"elevation[{level}].alphaDark", spec.Color.Dark.A, want.GetProperty("alphaDark"));
        }

        Settle(levels, "elevation");
    }

    [Fact]
    public void Motion()
    {
        var duration = Handoff.GetProperty("motion").GetProperty("duration");
        Value("motion.duration.fast", Primitives.Motion.FastMs, duration.GetProperty("fast"));
        Value("motion.duration.base", Primitives.Motion.BaseMs, duration.GetProperty("base"));
        Value("motion.duration.slow", Primitives.Motion.SlowMs, duration.GetProperty("slow"));

        // …and the rest of the section, which a three-constant test left unpinned. Reduced motion,
        // the gesture release glide, every named role's duration and the shipped spring are all
        // numbers the handoff publishes and the SDK answers for.
        var motion = Handoff.GetProperty("motion");
        Value("motion.reducedMotion.ms", Primitives.Motion.ReducedCrossfadeMs,
            motion.GetProperty("reducedMotion").GetProperty("ms"));
        Value("motion.releaseGlide.ms", Primitives.Motion.BaseMs,
            motion.GetProperty("releaseGlide").GetProperty("ms"));

        foreach (var (name, spec) in new (string, MotionSpec)[] {
            ("press", Primitives.Motion.Press), ("state", Primitives.Motion.State),
            ("enter", Primitives.Motion.Enter), ("exit", Primitives.Motion.Exit), ("flight", Primitives.Motion.Flight) })
            if (Published(motion.GetProperty("roles"), name, $"motion.roles.{name}", out var role))
                Value($"motion.roles.{name}.ms", spec.DurationMs, role.GetProperty("ms"));

        var spring = motion.GetProperty("spring").GetProperty("default");
        Value("motion.spring.default.stiffness", SpringSpec.Default.Stiffness,
            spring.GetProperty("stiffness"));
        Value("motion.spring.default.damping", SpringSpec.Default.Damping, spring.GetProperty("damping"));
        Value("motion.spring.default.mass", SpringSpec.Default.Mass, spring.GetProperty("mass"));

        Settle(motion, "motion");
    }

    /// <summary>
    /// Both densities. Compact is where the handoff and the implementation most easily part company,
    /// because it is the column a transcription skips.
    /// </summary>
    /// <summary>What a size publishes, and the subset density changes.</summary>
    private static readonly string[] All =
        ["height", "padX", "gap", "labelSize", "iconSize", "radius", "hit", "avatarInitials"];

    private static readonly string[] DensityVaries = ["height", "padX", "labelSize", "hit"];

    [Fact]
    public void ControlMetrics()
    {
        var metrics = Handoff.GetProperty("controlMetrics");
        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            var name = size.ToString().ToLowerInvariant();
            if (!Published(metrics, name, $"controlMetrics.{name}", out var want)) continue;

            Read(want, size, Density.Comfortable, name, All);
            // The compact column publishes only what DENSITY changes. The handoff says so itself —
            // "Gap, Icon and Radius take no density" — so asking for those here would report the
            // design system as missing values it deliberately does not repeat.
            if (Published(want, "compact", $"controlMetrics.{name}.compact", out var compact))
                Read(compact, size, Density.Compact, $"{name}.compact", DensityVaries);
        }

        // The one control number that moves with NEITHER size nor density, so it has no rung and
        // sits beside the table instead of inside it.
        if (Published(metrics, "buttonMinWidth", "controlMetrics.buttonMinWidth", out var minWidth))
            Value("controlMetrics.buttonMinWidth", Sizing.ButtonMinWidth, minWidth);

        Settle(metrics, "controlMetrics");

        void Read(JsonElement want, SizeVariant size, Density density, string label, string[] keys)
        {
            foreach (var (key, value) in new (string, float)[] {
                ("height", Sizing.Height(size, density)), ("padX", Sizing.PaddingX(size, density)),
                ("gap", Sizing.Gap(size)), ("labelSize", Sizing.LabelSize(size, density)),
                ("iconSize", Sizing.Icon(size)), ("radius", Sizing.Radius(size)),
                ("hit", Sizing.HitTarget(size, density)),
                // Belongs to ONE control rather than to the ladder, and published per size for the
                // same reason the ladder is: it moves with SizeVariant, so the handoff holds it and
                // the component does not get to invent it.
                ("avatarInitials", Sizing.AvatarInitials(size)) })
            {
                if (!keys.Contains(key)) continue;
                if (Published(want, key, $"controlMetrics.{label}.{key}", out var expected))
                    Value($"controlMetrics.{label}.{key}", value, expected);
            }
        }
    }

    // ---- shape of the vocabulary itself -----------------------------------------------------------

    /// <summary>
    /// The enums, by ORDINAL. An attribute crosses assemblies by name and an enum value crosses the
    /// wire by number, so a reordering that reads as cosmetic is a different colour on the client.
    /// </summary>
    [Fact]
    public void EnumOrdinals()
    {
        var variants = Handoff.GetProperty("variants").GetProperty("values");
        foreach (var property in variants.EnumerateObject())
        {
            Enum.TryParse<Variant>(property.Name, out var variant).Should().BeTrue(
                $"the handoff names Variant.{property.Name}");
            Value($"Variant.{property.Name}", (int)variant, property.Value);
        }

        var sizes = Handoff.GetProperty("sizeVariants").GetProperty("values");
        var index = 0;
        foreach (var name in sizes.EnumerateArray())
        {
            Enum.TryParse<SizeVariant>(name.GetString(), out var size).Should().BeTrue(
                $"the handoff names SizeVariant.{name.GetString()}");
            _consumed.Add($"enum.sizeVariants[{index}]");
            if ((int)size != index)
                _differed.Add($"SizeVariant.{name.GetString()}: handoff {index} · sdk {(int)size}");
            index++;
        }

        // Density and StyleChannels are published the same way and were not read. StyleChannels is
        // a FLAGS enum on the wire — reordering it changes what a transition animates, silently.
        foreach (var property in Handoff.GetProperty("controlMetrics")
                     .GetProperty("density").GetProperty("values").EnumerateObject())
        {
            Enum.TryParse<Density>(property.Name, out var density).Should().BeTrue(
                $"the handoff names Density.{property.Name}");
            Value($"enum.density.{property.Name}", (int)density, property.Value);
        }

        foreach (var property in Handoff.GetProperty("motion")
                     .GetProperty("styleChannels").GetProperty("values").EnumerateObject())
        {
            Enum.TryParse<StyleChannels>(property.Name, out var channel).Should().BeTrue(
                $"the handoff names StyleChannels.{property.Name}");
            Value($"enum.styleChannels.{property.Name}", (int)channel, property.Value);
        }

        Settle(Handoff.GetProperty("variants"), "enum");
    }
}
