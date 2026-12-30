using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// EVERY LOOK THE CATALOG WRITES IS MOVED BY ITS THEME SLOT, OR IS LISTED WITH THE SLICE THAT MOVES IT (#2567, slice 1 of
/// #2452). #938 gave every family of the catalog a theme slot and #1545 gave every component a <c>style</c>; nothing held
/// that a slot REACHES what its component draws. A <c>DataTable</c>'s header is set in <c>TypeRole.Caption</c> beside a slot
/// that states its fill (#813), a <c>TextInput</c>'s label is <c>theme.TextSecondary</c> beside a slot that states the
/// field's fill (#815), what a <c>Button</c> draws for each variant is a <c>switch</c>: each was found by reading one
/// component.
/// <para>
/// This is the same differential <c>StyleCoverageSuite</c> (#2527) runs one level down, and it measures the built tree, so
/// how the source is written cannot fool it: every control of <see cref="ComponentCatalog"/>, in every cell of its variant
/// matrix and in each form <see cref="ControlForm"/> says, is built under a probe theme and under the same theme with every
/// member of every slot record set to another value (<see cref="LookCensus"/>), the two trees are walked side by side
/// before any realizer (<see cref="LookWalk"/>), and a look that is the same in both is one no slot moves. The reverse
/// question is asked too, which a reading of the source cannot: a slot member that changes no component it styles.
/// </para>
/// <para>
/// What the census names is a line of its family's baseline under <c>Coverage/catalog-look/</c>, with the slice that moves it
/// or <c>kept:</c> and why the look is the component's own. The lists may ONLY SHRINK.
/// </para>
/// </summary>
public class CatalogLookTests(ITestOutputHelper output)
{
    private const string UpdateVariable = "EQ_UPDATE_CATALOG_LOOK";

    /// <summary>What the census found of the real catalog, drawn once for every test that asks.</summary>
    private sealed record Found(LookCensus Census, SortedSet<string> Unmoved, IReadOnlyList<(ThemeSlot Slot, string Leaf)> Dead);

    private static readonly Lazy<Found> Catalog = new(() =>
    {
        var census = new LookCensus(ControlMatrix.Controls().Where(control => control.Unbuilt is null), ThemeSlot.OfTheTheme());
        var unmoved = census.Unmoved();
        return new Found(census, unmoved, census.MovesNothing());
    });

    // ---- the census reaches everything it should -------------------------------------------------

    /// <summary>
    /// THE ENUMERATION ITSELF, before a look is read: the catalog is derived and holds the components the SDK ships; each is
    /// drawn in a cell or is a line of the variant matrix's baseline with its reason; and every slot property of the theme is
    /// among the records the census moves, with a second value for each of its members.
    /// </summary>
    [Fact]
    public void TheCensus_ReachesEveryComponentAndEverySlot()
    {
        ComponentCatalog.Components.Should().Contain([typeof(Button), typeof(DataTable), typeof(TextInput)],
            "the catalog is derived from the build output and holds what the SDK ships");

        var found = Catalog.Value;
        var matrix = ShrinkingBaseline.Read(ShrinkingBaseline.PathOf("variant-matrix.baseline.txt")).Keys.ToList();
        var unreached = ControlMatrix.Controls()
            .Where(control => !found.Census.Built.Contains(control.Type) && !matrix.Any(line => line.StartsWith($"{control.Name}: not built", StringComparison.Ordinal)))
            .Select(control => control.Name).ToList();
        unreached.Should().BeEmpty("a component is built in a cell, or is a line of variant-matrix.baseline.txt with why it cannot be");

        // A cell the probe theme cannot draw is a cell that cannot exist, which the variant matrix lists with its reason: the census
        // draws the same cells, and a refusal of its own would be a component it silently stopped reading.
        var undrawn = found.Census.Undrawn.Select(line => line[..line.IndexOf(" [", StringComparison.Ordinal)]).Distinct()
            .Where(name => !matrix.Any(line => line.StartsWith($"{name} · ", StringComparison.Ordinal))).ToList();
        undrawn.Should().BeEmpty("a component the census cannot draw in a cell is a line of variant-matrix.baseline.txt");

        // The slots, by a definition of their own: every property of the theme whose type merges over itself, as a component's
        // style does (CatalogCustomizationTests), is among the ones the census derived from the theme bridge; and every one the
        // census moves is a property of the theme answering a record named for what it styles.
        var merging = typeof(IAppTheme).GetProperties()
            .Where(property => property.PropertyType.GetMethod("Merge", BindingFlags.Public | BindingFlags.Static, [property.PropertyType, property.PropertyType]) is { } merge
                && merge.ReturnType == property.PropertyType)
            .Select(property => property.Name).ToList();
        var moves = ThemeSlot.OfTheTheme().Select(slot => slot.Name).ToList();
        moves.Should().Contain(merging, "every slot property of the theme is a slot the census moves");
        moves.Select(name => typeof(IAppTheme).GetProperty(name)!.PropertyType.Name).Should().OnlyContain(name => name.EndsWith("Theme", StringComparison.Ordinal));

        var moved = found.Census.Moved(0);
        foreach (var slot in ThemeSlot.OfTheTheme())
            typeof(IAppTheme).GetProperty(slot.Name)!.GetValue(moved).Should().NotBe(slot.StatedBy(found.Census.Probe),
                $"the moved theme answers another {slot.Record.Name} than the probe theme's");
    }

    // ---- the two themes differ in slot values alone ----------------------------------------------

    /// <summary>
    /// Every leaf member of every slot record, a ladder's every rung and a nested slot's every member, is moved to a value that
    /// differs from the one the probe theme states, at every rank, asserted member by member. The members are found here WITHOUT the
    /// census's own reflection, twice: by walking every public property of the record types (a property that is neither a record
    /// nor settable would be skipped by the census and is a failure here by name), and through the theme's JSON
    /// (<c>ThemeBridge.SerializeJson</c>), where every leaf the moved theme writes must be written another way than the probe
    /// theme writes it, and every leaf the probe theme writes must be among them. A slot that is its record's own default is
    /// written as a marker and not leaf by leaf (#2568), so there the moved theme must write the slot out, and its leaves are
    /// held by value alone. A list of colours is compared by its elements.
    /// </summary>
    [Fact]
    public void EveryLeafOfEverySlot_IsMovedToAValueThatDiffersFromTheProbeThemes()
    {
        var census = Catalog.Value.Census;
        var slots = ThemeSlot.OfTheTheme();

        // 1. Every public property of every record type is a leaf the census moves, a record it descends into, or a failure.
        var reflected = new List<string>();
        var skipped = new List<string>();
        // A kind of a slot, a record of the slot's own type, is walked once, as the census walks it (ThemeSlot).
        void Walk(Type record, string path, Type slot, bool kind)
        {
            foreach (var property in record.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var core = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                if (property.SetMethod is not { IsPublic: true }) { skipped.Add($"{path}.{property.Name}: no public setter"); continue; }
                if (core.IsClass && core != typeof(string) && core.Assembly == typeof(IAppTheme).Assembly && core.GetProperties().Any(inner => inner.SetMethod is { IsPublic: true }))
                {
                    if (core != slot || !kind) Walk(core, $"{path}.{property.Name}", slot, kind || core == slot);
                }
                else reflected.Add($"{path}.{property.Name}");
            }
        }
        foreach (var slot in slots) Walk(slot.Record, slot.Record.Name, slot.Record, false);
        skipped.Should().BeEmpty("a member the census cannot set is a member it cannot move");
        slots.SelectMany(slot => slot.Leaves).Select(leaf => leaf.Path).Should().BeEquivalentTo(reflected,
            "every property of every record is a leaf the census moves");

        // 2. Moved, by the theme's own JSON.
        var wrong = new List<string>();
        // A leaf's value is compared whole, as the census moves it: a border's alignment or a colour's role is part of
        // one value, which differs when any of it does.
        static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];
        var whole = slots.SelectMany(slot => slot.Leaves.Select(leaf =>
            string.Join(".", leaf.Chain.Select(member => Camel(member.Name)).Prepend(slot.Name)))).ToHashSet(StringComparer.Ordinal);
        Dictionary<string, string> Leaves(IAppTheme theme)
        {
            using var json = System.Text.Json.JsonDocument.Parse(eQuantic.UI.Web.ThemeBridge.SerializeJson(theme));
            var found = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var slot in slots)
                if (json.RootElement.TryGetProperty(Camel(slot.Name), out var written))
                    Flatten(slot.Name, written, found, whole);
            return found;
        }
        var probe = Leaves(census.Probe);
        probe.Should().NotBeEmpty("the probe theme states slots, and the JSON says so");
        for (var rank = 0; rank < census.Ranks; rank++)
        {
            var moved = Leaves(census.Moved(rank));
            foreach (var (path, value) in probe)
                if (slots.Any(slot => slot.Name == path))
                {
                    if (!moved.Keys.Any(leaf => leaf.StartsWith(path + ".", StringComparison.Ordinal)))
                        wrong.Add($"{path} at rank {rank}: a marker in the probe theme, and not written out by the moved one");
                }
                else if (!moved.TryGetValue(path, out var now)) wrong.Add($"{path} at rank {rank}: written by the probe theme and not by the moved one");
                else if (now == value) wrong.Add($"{path} at rank {rank}: {value}");
        }
        foreach (var line in wrong) output.WriteLine(line);
        wrong.Should().BeEmpty("a leaf moved to the value the probe theme states would make a slot that is read look unread");

        // The leaves the census moves, by value: a list is the same list when its elements are.
        foreach (var slot in slots)
        {
            var stated = slot.StatedBy(census.Probe);
            for (var rank = 0; rank < census.Ranks; rank++)
            {
                var moved = slot.Moved(stated, _ => true, (leaf, held) => leaf.Candidates(held)[Math.Min(rank, leaf.Candidates(held).Count - 1)]);
                foreach (var leaf in slot.Leaves)
                    SlotLeaf.SameValue(leaf.Read(moved), leaf.Read(stated)).Should().BeFalse($"{leaf.Path} at rank {rank} is moved");
            }
        }
        SlotLeaf.SameValue(new[] { new ColorToken(Color.Black) }, new List<ColorToken> { new(Color.Black) }).Should().BeTrue("two lists of the same colours are the same value");
        SlotLeaf.SameValue(new[] { new ColorToken(Color.Black) }, new[] { new ColorToken(Color.White) }).Should().BeFalse();
    }

    private static void Flatten(string path, System.Text.Json.JsonElement element, Dictionary<string, string> into,
        IReadOnlySet<string> whole)
    {
        if (element.ValueKind == System.Text.Json.JsonValueKind.Object && !whole.Contains(path))
            foreach (var member in element.EnumerateObject()) Flatten($"{path}.{member.Name}", member.Value, into, whole);
        else into[path] = element.GetRawText();
    }

    /// <summary>The foundation is the same under the probe theme and under every moved theme, member by member: the colours, the
    /// variants', the type scale, the shape scale, the elevations and the rest of what the theme answers that is no slot.</summary>
    [Fact]
    public void TheFoundation_IsTheSameUnderTheProbeThemeAndEveryMovedTheme()
    {
        var census = Catalog.Value.Census;
        var slots = ThemeSlot.OfTheTheme().Select(slot => slot.Name).ToHashSet(StringComparer.Ordinal);
        var different = new List<string>();
        for (var rank = 0; rank < census.Ranks; rank++)
        {
            var moved = census.Moved(rank);
            foreach (var member in typeof(IAppTheme).GetMembers(BindingFlags.Public | BindingFlags.Instance)
                         .Where(member => member is PropertyInfo or MethodInfo { IsSpecialName: false } && !slots.Contains(member.Name) && member.Name != nameof(IAppTheme.Values)))
            {
                foreach (var (name, now, then) in Compare(member, census.Probe, moved))
                    if (!Equals(now, then)) different.Add($"{name}: {now} then {then}");
            }
        }
        different.Should().BeEmpty("only slot values differ between the themes");
    }

    private static IEnumerable<(string Name, object? Probe, object? Moved)> Compare(MemberInfo member, IAppTheme probe, IAppTheme moved)
    {
        switch (member)
        {
            case PropertyInfo property:
                yield return (property.Name, property.GetValue(probe), property.GetValue(moved));
                break;
            case MethodInfo { Name: nameof(IAppTheme.Colors) } method:
                foreach (var variant in Enum.GetValues<Variant>()) yield return ($"Colors({variant})", method.Invoke(probe, [variant]), method.Invoke(moved, [variant]));
                break;
            case MethodInfo { Name: nameof(IAppTheme.Type) } method:
                foreach (var role in Enum.GetValues<TypeRole>()) yield return ($"Type({role})", method.Invoke(probe, [role]), method.Invoke(moved, [role]));
                break;
            case MethodInfo { Name: nameof(IAppTheme.Elevation) } method:
                foreach (var level in Enumerable.Range(0, 6)) yield return ($"Elevation({level})", method.Invoke(probe, [level]), method.Invoke(moved, [level]));
                break;
            case MethodInfo { Name: nameof(IAppTheme.Shape) } method:
                foreach (var scale in Enum.GetValues<ShapeScale>()) yield return ($"Shape({scale})", method.Invoke(probe, [scale]), method.Invoke(moved, [scale]));
                break;
            case MethodInfo { Name: nameof(IAppTheme.Code) } method:
                foreach (var kind in Enum.GetValues<CodeTokenKind>()) yield return ($"Code({kind})", method.Invoke(probe, [kind]), method.Invoke(moved, [kind]));
                break;
            default:
                throw new InvalidOperationException($"IAppTheme.{member.Name} is a member the foundation test cannot ask: say how to compare it.");
        }
    }

    /// <summary>A slot record with a member of a type the census has no second value for fails, naming the record, the member and
    /// the type: the question to answer when a slot gains a kind of member.</summary>
    [Fact]
    public void ASlotMemberOfAnUnknownType_FailsNamingTheRecordTheMemberAndTheType()
    {
        var slot = ThemeSlot.CarriedIn(typeof(OfAKindNoOneHasASecondValueFor));
        var asked = () => slot.Leaves.Single().Candidates(null);
        asked.Should().Throw<InvalidOperationException>().Which.Message
            .Should().Contain(nameof(OfAKindNoOneHasASecondValueFor)).And.Contain(nameof(OfAKindNoOneHasASecondValueFor.Span)).And.Contain(nameof(TimeSpan));
    }

    private sealed record OfAKindNoOneHasASecondValueFor
    {
        public TimeSpan? Span { get; init; }
    }

    /// <summary>The probe theme answers what Photon answers: a member it leaves to the interface is one Photon leaves to it too, so
    /// a member Photon starts answering is one the probe starts forwarding, or fails here by name.</summary>
    [Fact]
    public void TheProbeTheme_LeavesToTheInterfaceOnlyWhatPhotonLeavesToIt()
    {
        var probe = typeof(ProbeTheme);
        var photon = typeof(PhotonTheme);
        var left = probe.GetInterfaceMap(typeof(IAppTheme)).TargetMethods
            .Where(method => method.DeclaringType != probe).Select(method => method.Name).ToHashSet();
        var photonAnswers = photon.GetInterfaceMap(typeof(IAppTheme)).TargetMethods
            .Where(method => method.DeclaringType == photon).Select(method => method.Name).ToHashSet();
        left.Should().NotBeEmpty("the probe leaves the colours Photon derives to the interface, over its own foundation");
        left.Intersect(photonAnswers).Should().BeEmpty("Photon answers these itself, so the probe must forward them");
    }

    /// <summary>A switch of a control the catalog builds its own way is thrown although its property only reads: an icon button is
    /// drawn selected and disabled, as it was while an initializer set both (#2143).</summary>
    [Fact]
    public void AnOverriddenControl_IsDrawnWithEachSwitchItsConstructorTakes()
    {
        var census = Catalog.Value.Census;
        VisualNode Drawn(string switched)
        {
            var form = census.Forms.Single(form => form.Control.Type == typeof(IconButton) && form.Name == $"plain {switched} flipped");
            return form.Build(ControlMatrix.CellsOf(form.Control).First());
        }

        var selected = Drawn("Selected").Should().BeOfType<IconButton>().Subject;
        (selected.Selected, selected.Disabled, selected.Label).Should().Be((true, false, "x"));
        var disabled = Drawn("Disabled").Should().BeOfType<IconButton>().Subject;
        (disabled.Selected, disabled.Disabled, disabled.Label).Should().Be((false, true, "x"));
    }

    // ---- the census's own components -------------------------------------------------------------

    private static readonly Type[] ProbeTypes =
    [
        typeof(WritesBesideItsSlot), typeof(ReadsItsSlot), typeof(ShowsWhatItIsHanded), typeof(LeavesAMemberUnread),
        typeof(BuildsAnother), typeof(ReadsInOneVariantOnly), typeof(WritesAFoundationColour), typeof(ClampsItsSlot), typeof(RefusesMostSizes),
        typeof(ChangesShapeWithItsSlot), typeof(ReadsFromTheSecondItem), typeof(PlacesByItsData), typeof(RefusesItsFilledForm),
        typeof(RefusesEverySize), typeof(WritesZeros), typeof(WrapsWithItsSlot), typeof(LaysALayerWithItsSlot), typeof(ReadsAtAnIntegersDefault), typeof(ReadsOneRung), typeof(TakesOneFromAnother),
    ];

    private static readonly LookProbeSlot StatedByTheProbeTheme = new() { Gap = 8, Clamped = 5, IconSize = 24 };

    /// <summary>The census of the components above, with a slot of their own the theme carries in its values: the probe the tests
    /// below ask what the instrument names, in the condition it exists for.</summary>
    private static readonly Lazy<(LookCensus Census, SortedSet<string> Unmoved, IReadOnlyList<string> Refused,
        IReadOnlyList<(ThemeSlot Slot, string Leaf)> Dead)> Probe = new(() =>
    {
        var controls = ControlMatrix.Of(ProbeTypes).Select(control => control.Type == typeof(ShowsWhatItIsHanded)
            ? control with { Override = () => new ShowsWhatItIsHanded(new Text("Save", TypeRole.BodyM, new ColorToken(Color.FromRgb(1, 2, 3)))) }
            : control);
        var census = new LookCensus(controls, [ThemeSlot.CarriedIn(typeof(LookProbeSlot))], StatedByTheProbeTheme);
        // What the forward direction alone refused: the reverse one refuses a value too, when it moves one member alone.
        var unmoved = census.Unmoved();
        var refused = census.Refused.Keys.Select(value => value.Leaf).Distinct().ToList();
        return (census, unmoved, refused, census.MovesNothing());
    });

    /// <summary>A look written beside the slot is named by the component, the node and its value; the same text read from the
    /// slot, with the SDK's own role as its fallback, is not. A slot's fallback that IS the value the probe theme states does
    /// not hide that the slot is read: the moved theme states another.</summary>
    [Fact]
    public void ALookWrittenBesideTheSlot_IsNamed_AndOneReadFromItIsNot()
    {
        var entries = Probe.Value.Unmoved;
        entries.Should().Contain("WritesBesideItsSlot  Text.Role  Caption");
        entries.Where(entry => entry.StartsWith("ReadsItsSlot  ", StringComparison.Ordinal)).Should().BeEmpty(
            "its role and its padding are the slot's, and the SDK's own number it falls back to is the probe theme's");
    }

    /// <summary>A look is attributed to the innermost component of the catalog whose build made it: a component that builds
    /// another is not named for the inner one's looks.</summary>
    [Fact]
    public void ALook_IsNamedForTheInnermostComponentThatWroteIt()
    {
        var entries = Probe.Value.Unmoved;
        entries.Where(entry => entry.StartsWith("BuildsAnother  ", StringComparison.Ordinal)).Should().BeEmpty(
            "the border and the role are the inner component's, which draws them wherever it is placed");
        entries.Should().Contain("WritesBesideItsSlot  Box.Border.Top.Width  1");
    }

    /// <summary>A colour of the foundation read directly is named by its role, a state's diff is read, and a fill, an alignment, a
    /// clip and a line limit are anatomy and no entry.</summary>
    [Fact]
    public void AFoundationColour_AndAStatesDiff_AreNamed_AndAnatomyIsNot()
    {
        var entries = Probe.Value.Unmoved.Where(entry => entry.StartsWith("WritesAFoundationColour  ", StringComparison.Ordinal)).ToList();
        entries.Should().Contain(["WritesAFoundationColour  Box.Foreground  TextSecondary", "WritesAFoundationColour  Box.Hover.Background  SurfaceSubtle"]);
        entries.Should().NotContain(entry => entry.Contains("Width") || entry.Contains("Cross") || entry.Contains("Clip")
            || entry.Contains("MaxLines") || entry.Contains("Align"), "a fill, an alignment, a clip and a line limit are what the component is");
    }

    /// <summary>A node the developer handed the component keeps the role they gave it under any theme: it is not the component's.</summary>
    [Fact]
    public void TheDevelopersNode_IsNotTheComponentsLook()
    {
        Probe.Value.Unmoved.Where(entry => entry.StartsWith("ShowsWhatItIsHanded  ", StringComparison.Ordinal)).Should().BeEmpty(
            "the Text it is handed is the developer's, and the padding around it is the slot's");
    }

    /// <summary>A slot value the component clamps away does not report the member as unread: the census asks with each second value
    /// a member has, and a look is unmoved only when none of them moved it.</summary>
    [Fact]
    public void AValueTheComponentClampsAway_DoesNotHideThatTheSlotIsRead()
    {
        Probe.Value.Unmoved.Where(entry => entry.StartsWith("ClampsItsSlot  ", StringComparison.Ordinal)).Should().BeEmpty(
            "the first value the member is moved to changes nothing here, a later one does");
        Probe.Value.Dead.Select(dead => dead.Leaf).Should().NotContain("LookProbeSlot.Clamped");
    }

    /// <summary>
    /// A value a component refuses (an icon it draws at four sizes alone) is no verdict on any look: the census finds the one
    /// member whose value it was and drops that value for it alone, so the icon's colour beside it is still asked, the member it
    /// refused is not called dead, and no other member loses a value.
    /// </summary>
    [Fact]
    public void AValueAComponentRefuses_IsFoundAndDropped_ForThatMemberAlone()
    {
        var found = Probe.Value;
        found.Refused.Should().BeEquivalentTo(["LookProbeSlot.IconSize", "LookProbeSlot.StrictSize"],
            "the refusal is the icon size's, and the other members moved with it keep every value they have");
        found.Census.Unmeasured.Should().BeEmpty("a cell that some rank could draw is measured");
        found.Unmoved.Should().Contain("RefusesMostSizes  Icon.Color  TextMuted", "the icon's colour is read from the foundation");
        found.Dead.Select(dead => dead.Leaf).Should().NotContain("LookProbeSlot.IconSize");
    }

    /// <summary>
    /// A member every second value of which a component refuses has no verdict: it is listed as unmeasured, which blinds the census, and
    /// is never called dead. (A/B: counting a refused value as a drawn one makes <c>LookProbeSlot.StrictSize</c> a dead member.)
    /// </summary>
    [Fact]
    public void AMemberEveryValueOfWhichIsRefused_IsUnmeasured_AndNeverDead()
    {
        Probe.Value.Dead.Select(dead => dead.Leaf).Should().NotContain("LookProbeSlot.StrictSize");
        Probe.Value.Census.UnmeasuredLeaves.Should().ContainSingle().Which.Should().StartWith("LookProbeSlot.StrictSize");
        Probe.Value.Census.Blind([]).Should().Contain(line => line.Contains("StrictSize"));
    }

    /// <summary>
    /// A zero written on a member that can be unset (an opacity: something wrote it) is a look, and one on a member that cannot
    /// (a border width, which is zero whether or not anything wrote it) says nothing. (A/B: skipping every zero loses the opacity.)
    /// </summary>
    [Fact]
    public void AZeroWrittenOnAMemberThatCanBeUnset_IsALook()
    {
        var entries = Probe.Value.Unmoved.Where(entry => entry.StartsWith("WritesZeros  ", StringComparison.Ordinal)).ToList();
        entries.Should().Contain("WritesZeros  Box.Opacity  0");
        entries.Should().NotContain(entry => entry.Contains("BorderWidth"));
    }

    /// <summary>A member no component reads is named by its record, and a member read in one variant alone is not dead.</summary>
    [Fact]
    public void AMemberNoComponentReads_IsNamed_AndOneReadInOneVariantAloneIsNot()
    {
        Probe.Value.Dead.Select(dead => dead.Leaf).Where(leaf => leaf.Count(character => character == '.') == 1)
            .Should().BeEquivalentTo(["LookProbeSlot.Dead"], "TitleRole, Gap, Clamped and the outline's width are each read by a component of the probe");
    }

    /// <summary>
    /// A table none of whose leaves moves anything is ONE name, its path: the highest such record below the slot, so a table dead
    /// whole is not named by its sides, and a side dead whole beside one that is read is. A leaf that moves breaks the name of
    /// every record above it, and the others of those records are named one by one. (A/B: naming by the leaf names the ten rungs of
    /// the unread table; naming by the record that holds the leaf names its two sides.)
    /// </summary>
    [Fact]
    public void ATableDeadWhole_IsOneName_AndALeafThatMovesBreaksIt()
    {
        Names(Probe.Value.Dead).Select(dead => dead.Name).Should().BeEquivalentTo(
        [
            "LookProbeSlot.Dead", "LookProbeSlot.Unread", "LookProbeSlot.Rungs.Compact",
            "LookProbeSlot.Rungs.Comfortable.Medium", "LookProbeSlot.Rungs.Comfortable.Large",
            "LookProbeSlot.Rungs.Comfortable.XLarge", "LookProbeSlot.Rungs.Comfortable.XSmall",
        ]);
    }

    /// <summary>
    /// A baseline says a table is dead ONCE: a line for a leaf beside its table's is a line the census does not find, and so is a
    /// table's line when one of its leaves moves, whose other leaves are then asked for one by one.
    /// </summary>
    [Fact]
    public void ALineForALeafBesideItsTable_AndATableWithALeafThatMoves_AreRefused()
    {
        var root = Scratch(out var customization, out var looks);
        try
        {
            File.WriteAllText(Path.Combine(customization, "a.baseline.txt"), "# owns: A\n");
            File.WriteAllText(Path.Combine(looks, "a.baseline.txt"),
                "LookProbeSlot.Unread  moves nothing  #1\nLookProbeSlot.Unread.Compact.Small  moves nothing  #1\nLookProbeSlot.Rungs  moves nothing  #1\n");
            var named = Names(Probe.Value.Dead).ToDictionary(dead => $"{dead.Name}  moves nothing", _ => (string?)"a.baseline.txt");

            var failures = new LookBaselines(customization, looks).Check(named, [], update: false, []);

            failures.Single(pair => pair.Key.Contains("no longer finds")).Value.Should().BeEquivalentTo(
                "a.baseline.txt:2  LookProbeSlot.Unread.Compact.Small  moves nothing", "a.baseline.txt:3  LookProbeSlot.Rungs  moves nothing");
            failures.Single(pair => pair.Key.Contains("no line of its family's baseline")).Value
                .Should().Contain("a.baseline.txt: LookProbeSlot.Rungs.Compact  moves nothing  <reason>")
                .And.Contain("a.baseline.txt: LookProbeSlot.Rungs.Comfortable.Large  moves nothing  <reason>");
        }
        finally { Directory.Delete(root, true); }
    }

    /// <summary>
    /// Two members that undo each other when they move together are both read, and neither is dead: the census moves many at
    /// once, and asks again in groups that part every two of them. (A/B: without the second asking both are named.)
    /// </summary>
    [Fact]
    public void TwoMembersThatUndoEachOther_AreNotDead() =>
        Probe.Value.Dead.Select(dead => dead.Leaf).Should().NotContain(["LookProbeSlot.Added", "LookProbeSlot.TakenOff"]);

    /// <summary>What the clock says is no look: a calendar rings another day once midnight passes, under the probe theme and under
    /// every moved one. A form is compared with one drawn earlier, so the earlier one is drawn again before a member is said to have
    /// moved it. (A/B: without that second drawing, every member asked after the day turned is said to move the form.)</summary>
    [Fact]
    public void ADayThatTurnsWhileTheCensusReads_IsNoMembersDoing()
    {
        var drawn = 0;
        var slot = ThemeSlot.CarriedIn(typeof(LookProbeSlot));
        var control = ControlMatrix.Of([typeof(LeavesAMemberUnread)]).Single() with
        {
            Override = () => new LeavesAMemberUnread(++drawn > 2 ? "Tuesday" : "Monday"),
        };
        var census = new LookCensus([control], [slot], StatedByTheProbeTheme);
        drawn = 0;

        census.MovesNothing().Select(dead => dead.Leaf).Should().BeEquivalentTo(
            slot.Leaves.Select(leaf => leaf.Path).Where(path => path != "LookProbeSlot.Gap"), "the component reads its gap and nothing else");
        drawn.Should().BeGreaterThan(2, "the day turned while the census was reading");
    }

    // ---- the baseline ----------------------------------------------------------------------------

    /// <summary>A line is a key and its reason, the key being three fields, or two when the second says what is silent; and a
    /// reason is decided only when it names the slice (<c>#N</c>) or says <c>kept:</c> and why.</summary>
    [Theory]
    [InlineData("DataTable  Text.Role  Caption  #813", "DataTable  Text.Role  Caption", "#813")]
    [InlineData("DataTable  Text.Role  Caption  later", "DataTable  Text.Role  Caption", "later")]
    [InlineData("ButtonTheme.Gap  moves nothing  #2568: why", "ButtonTheme.Gap  moves nothing", "#2568: why")]
    [InlineData("ListView  draws no look  kept: a list of rows is drawn in layout", "ListView  draws no look", "kept: a list of rows is drawn in layout")]
    public void ALine_IsItsKeyAndItsReason(string line, string key, string reason)
    {
        var parsed = LookFamily.Parse(line, 1);
        parsed.Key.Should().Be(key);
        parsed.Reason.Should().Be(reason);
    }

    [Theory]
    [InlineData("#813", true)]
    [InlineData("#2568: the button's kinds are recipes", true)]
    [InlineData("kept: the table's own rule", true)]
    [InlineData("later", false)]
    [InlineData("", false)]
    [InlineData("see #813", false)]
    [InlineData("kept:", false)]
    public void AReason_IsDecidedOnlyWhenItNamesTheSliceOrSaysWhyItIsKept(string reason, bool decided) =>
        LookFamily.Decided.IsMatch(reason).Should().Be(decided);

    /// <summary>Regenerating removes the lines the census no longer finds and keeps every other line and its reason where it is.</summary>
    [Fact]
    public void Regenerating_RemovesLines_AndNeverWritesOne()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(folder.FullName, "family.baseline.txt");
            File.WriteAllText(path, "# a family\nA  Text.Role  Caption  #1\nB  Text.Role  Label  kept: its own\n");
            var family = (LookFamily)Activator.CreateInstance(typeof(LookFamily), BindingFlags.NonPublic | BindingFlags.Instance, null,
                ["family", path, new HashSet<string>()], null)!;
            family.Shrink(new HashSet<string> { "B  Text.Role  Label", "C  Text.Role  Body" });
            File.ReadAllText(path).Should().Be("# a family\nB  Text.Role  Label  kept: its own\n", "A left, B stayed with its reason, and C was never written");
        }
        finally { folder.Delete(true); }
    }

    // ---- what the census cannot see --------------------------------------------------------------

    /// <summary>
    /// A form a control refuses whole is a form whose looks the census does not read, and the lines of a baseline for them would read as
    /// no longer found, and be removed by the regenerator. So the census says it is BLIND while it holds one, and neither its test nor
    /// the regenerator goes on. (A/B: <c>Blind</c> without the dropped forms passes this test with the control's filled form gone.)
    /// </summary>
    [Fact]
    public void AFormAControlRefuses_MakesTheCensusBlind()
    {
        Probe.Value.Census.Dropped.Should().ContainSingle().Which.Should().Contain(nameof(RefusesItsFilledForm));
        Probe.Value.Census.Blind([]).Should().Contain(line => line.Contains(nameof(RefusesItsFilledForm)),
            "the census is blind to what the filled form of that control draws");
    }

    /// <summary>A member a component reads only between two items is no dead member: the filled form holds three elements, so the
    /// first, the middle and the last each differ. (A/B: with one element, <c>LookProbeSlot.SeparatorColor</c> is named dead.)</summary>
    [Fact]
    public void AMemberReadOnlyBetweenTwoItems_IsNotDead()
    {
        Probe.Value.Dead.Select(dead => dead.Leaf).Should().NotContain("LookProbeSlot.SeparatorColor");
    }

    /// <summary>A member a component reads only while an integer it may go without is at its default, beside something to show, is no
    /// dead member: a row of two lines whose filled form asks for three. (A/B: without the form that puts the optional integers back,
    /// <c>LookProbeSlot.OneLinePadding</c> is named dead.)</summary>
    [Fact]
    public void AMemberReadOnlyAtAnOptionalIntegersDefault_IsNotDead()
    {
        Probe.Value.Census.Forms.Select(form => form.Label).Should().Contain(label =>
            label.Contains(nameof(ReadsAtAnIntegersDefault)) && label.EndsWith("[filled, its optional integers at rest]"));
        Probe.Value.Dead.Select(dead => dead.Leaf).Should().NotContain("LookProbeSlot.OneLinePadding");
    }

    /// <summary>
    /// What the data decides is layout: the bars are sized by their values and drawn at an opacity of their own, and the census names
    /// the opacity, a look, and not the size, which another data set changes. (A/B: without the twin, <c>PlacesByItsData  Box.Height  10</c>
    /// is an entry.)
    /// </summary>
    [Fact]
    public void WhatTheDataDecides_IsNoLook()
    {
        var entries = Probe.Value.Unmoved.Where(entry => entry.StartsWith("PlacesByItsData  ", StringComparison.Ordinal)).ToList();
        entries.Should().Contain("PlacesByItsData  Box.Opacity  0.5");
        entries.Should().NotContain(entry => entry.Contains("Box.Height"), "the height is the value times ten");
    }

    /// <summary>
    /// A slot value that adds or removes a node moves the node's EXISTENCE, not what it carries: a component that draws a padded
    /// wrapper unless the slot says no padding still writes the wrapper's opacity and the line's. (A/B: reading a node that exists in
    /// one tree alone as moved, or matching children by index, loses both entries.)
    /// </summary>
    [Fact]
    public void ASlotValueThatChangesTheShape_HidesNoLook()
    {
        Probe.Value.Unmoved.Where(entry => entry.StartsWith("ChangesShapeWithItsSlot  ", StringComparison.Ordinal))
            .Should().Contain(["ChangesShapeWithItsSlot  Box.Opacity  0.5", "ChangesShapeWithItsSlot  Box.Opacity  0.7"]);
    }

    /// <summary>A slot that draws a node in a box of its own leaves the node the same node: what the slot sets on it is
    /// moved by the slot (a button's spinner, in the box of its icon's look, #2602). (A/B: aligning a node with nothing when the
    /// other tree holds it in a box of its own lists the height as a look no slot moves.)</summary>
    [Fact]
    public void ASlotThatWrapsANode_StillMovesWhatItSetsOnIt()
    {
        Probe.Value.Unmoved.Where(entry => entry.StartsWith("WrapsWithItsSlot  ", StringComparison.Ordinal))
            .Should().NotContain(entry => entry.Contains("Box.Height"), "the height is the slot's gap, in a box or not");
    }

    /// <summary>A slot that lays a node over a layer of its own leaves the node the same node too (a field's row over its
    /// indicator, #815). (A/B: aligning a node with nothing when the other tree stacks it over another lists the height.)</summary>
    [Fact]
    public void ASlotThatLaysALayerUnderANode_StillMovesWhatItSetsOnIt()
    {
        Probe.Value.Unmoved.Where(entry => entry.StartsWith("LaysALayerWithItsSlot  ", StringComparison.Ordinal))
            .Should().NotContain(entry => entry.Contains("Box.Height"), "the height is the slot's gap, over a layer or not");
    }

    // ---- the baseline files ----------------------------------------------------------------------

    private static string Scratch(out string customization, out string looks)
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        customization = Directory.CreateDirectory(Path.Combine(root, "customization")).FullName;
        looks = Directory.CreateDirectory(Path.Combine(root, "looks")).FullName;
        return root;
    }

    /// <summary>
    /// A run of the regenerator is itself a run that passes: it removes the lines no longer found, then judges what is left against the
    /// families as they are now. (A/B: judging against the family objects read before the removal fails every line of the clean tree
    /// with "a line sits in a family that does not own what it names".)
    /// </summary>
    [Fact]
    public void TheRegenerator_RemovesWhatIsStale_AndItsOwnRunPasses()
    {
        var root = Scratch(out var customization, out var looks);
        try
        {
            File.WriteAllText(Path.Combine(customization, "a.baseline.txt"), "# owns: A\n");
            File.WriteAllText(Path.Combine(looks, "a.baseline.txt"), "# a\nA  Text.Role  Caption  #1\nA  Text.Role  Label  #1\n");
            var baselines = new LookBaselines(customization, looks);
            var named = new Dictionary<string, string?> { ["A  Text.Role  Caption"] = "a.baseline.txt" };

            baselines.Check(named, [], update: false, []).Keys.Should().ContainSingle().Which.Should().Contain("no longer finds");
            baselines.Check(named, [], update: true, []).Should().BeEmpty("the run that regenerates is a run that passes");
            File.ReadAllText(Path.Combine(looks, "a.baseline.txt")).Should().Be("# a\nA  Text.Role  Caption  #1\n");
        }
        finally { Directory.Delete(root, true); }
    }

    /// <summary>A census that is blind to something does not regenerate, and says so: the lines of what it cannot see would be removed.</summary>
    [Fact]
    public void TheRegenerator_RefusesWhileTheCensusIsBlind()
    {
        var root = Scratch(out var customization, out var looks);
        try
        {
            File.WriteAllText(Path.Combine(customization, "a.baseline.txt"), "# owns: A\n");
            var text = "# a\nA  Text.Role  Caption  #1\n";
            File.WriteAllText(Path.Combine(looks, "a.baseline.txt"), text);
            var failures = new LookBaselines(customization, looks).Check(new Dictionary<string, string?>(), [], update: true, ["a form refused whole: A"]);
            File.ReadAllText(Path.Combine(looks, "a.baseline.txt")).Should().Be(text, "a blind census removes nothing");
            failures.Keys.Should().Contain(key => key.Contains("blind"));
        }
        finally { Directory.Delete(root, true); }
    }

    /// <summary>A component two families own, and a baseline file no family reads, fail by name, where the first owner would have it
    /// silently and a stale line of the orphan would never be flagged.</summary>
    [Fact]
    public void AComponentOwnedTwice_AndAFileNobodyReads_Fail()
    {
        var root = Scratch(out var customization, out var looks);
        try
        {
            File.WriteAllText(Path.Combine(customization, "a.baseline.txt"), "# owns: A\n");
            File.WriteAllText(Path.Combine(customization, "b.baseline.txt"), "# owns: A B\n");
            File.WriteAllText(Path.Combine(looks, "c.baseline.txt"), "# c\nC  Text.Role  Caption  #1\n");
            var failures = new LookBaselines(customization, looks).Check(new Dictionary<string, string?>(), [], update: false, []);
            failures.Where(pair => pair.Key.Contains("more than one family")).SelectMany(pair => pair.Value).Should().ContainSingle().Which.Should().Contain("A: a.baseline.txt and b.baseline.txt");
            failures.Where(pair => pair.Key.Contains("nothing reads it")).SelectMany(pair => pair.Value).Should().ContainSingle().Which.Should().Be("c.baseline.txt");
        }
        finally { Directory.Delete(root, true); }
    }

    // ---- the catalog ----------------------------------------------------------------------------

    /// <summary>
    /// THE CENSUS OF THE REAL CATALOG. Every look no slot moves, every component that draws no look at all and every slot member
    /// that moves no component it styles is a line of its family's baseline with a decided reason, and every line is one the census
    /// still finds. A change that makes a component read a look from its slot leaves its line stale until the file is regenerated
    /// (<c>EQ_UPDATE_CATALOG_LOOK=1</c>, which removes and never writes, and does not run while the census is blind to anything).
    /// </summary>
    [Fact]
    public void EveryLook_IsMovedByItsSlot_OrIsListedWithItsReason()
    {
        var found = Catalog.Value;
        var matrix = ShrinkingBaseline.Read(ShrinkingBaseline.PathOf("variant-matrix.baseline.txt")).Keys.ToList();
        var blind = found.Census.Blind(matrix);
        foreach (var line in blind) output.WriteLine(line);
        blind.Should().BeEmpty("a census that cannot see a form, a cell or a member is no verdict on what it cannot see, and its absent looks "
            + "would be taken for looks that moved");

        var baselines = new LookBaselines();
        var (owners, _) = baselines.Owners();
        var families = baselines.Families();

        // Each key the census names, and the NAME of the family that owns it.
        var named = new Dictionary<string, string?>(StringComparer.Ordinal);
        var unowned = new List<string>();
        void Own(string key, string component)
        {
            if (owners.TryGetValue(component, out var owner)) named[key] = owner;
            else { named[key] = null; unowned.Add($"{key}  (no family owns {component})"); }
        }
        foreach (var entry in found.Unmoved) Own(entry, entry[..entry.IndexOf("  ", StringComparison.Ordinal)]);
        foreach (var type in found.Census.Silent) Own($"{type.Name}  draws no look", type.Name);
        foreach (var (slot, name) in Names(found.Dead)) named[$"{name}  moves nothing"] = SlotOwner(slot, found.Census, families, owners, unowned);

        var failures = baselines.Check(named, unowned, Environment.GetEnvironmentVariable(UpdateVariable) == "1", blind);
        foreach (var (why, lines) in failures)
        {
            foreach (var line in lines.Take(400)) output.WriteLine($"{why}: {line}");
            lines.Should().BeEmpty(why);
        }
    }

    /// <summary>What the census names of its dead leaves: each slot's own naming of them (<see cref="ThemeSlot.Named"/>).</summary>
    private static IEnumerable<(ThemeSlot Slot, string Name)> Names(IReadOnlyList<(ThemeSlot Slot, string Leaf)> dead) =>
        dead.GroupBy(found => found.Slot).SelectMany(slot =>
            slot.Key.Named(slot.Select(found => found.Leaf).ToHashSet(StringComparer.Ordinal)).Select(name => (slot.Key, name)));

    /// <summary>The family that owns a slot record: the one that declares it with <c># slots:</c>, or the one most of the components
    /// whose <c>Style</c> it is belong to.</summary>
    private static string? SlotOwner(ThemeSlot slot, LookCensus census, IReadOnlyList<LookFamily> families,
        Dictionary<string, string> owners, List<string> unowned)
    {
        var declared = families.Where(family => family.Slots.Contains(slot.Record.Name)).ToList();
        if (declared.Count == 1) return declared[0].Name;
        var styled = census.Controls.Where(control => control.Type.GetProperty("Style")?.PropertyType == slot.Record)
            .Where(control => owners.ContainsKey(control.Type.Name)).Select(control => owners[control.Type.Name]).ToList();
        var plurality = styled.GroupBy(family => family).OrderByDescending(group => group.Count()).ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => group.Key).FirstOrDefault();
        if (declared.Count == 0 && plurality is not null) return plurality;
        unowned.Add($"{slot.Record.Name}  ({(declared.Count > 1 ? "declared by more than one family" : "no component's Style is it, and no family declares it with `# slots:`")})");
        return null;
    }
}
