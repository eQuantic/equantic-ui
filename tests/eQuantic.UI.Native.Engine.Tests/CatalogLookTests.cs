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
    /// differs from the one the probe theme states, at every rank, asserted member by member. The members are read again here
    /// by a walk of the record types of their own, so a record the census's reflection skips fails here by name.
    /// </summary>
    [Fact]
    public void EveryLeafOfEverySlot_IsMovedToAValueThatDiffersFromTheProbeThemes()
    {
        var census = Catalog.Value.Census;
        var wrong = new List<string>();
        var reached = new HashSet<string>(StringComparer.Ordinal);
        foreach (var slot in ThemeSlot.OfTheTheme())
        {
            foreach (var path in MembersBelow(slot.Record, slot.Record.Name)) reached.Add(path);
            var stated = slot.StatedBy(census.Probe);
            for (var rank = 0; rank < census.Ranks; rank++)
            {
                var moved = slot.Moved(stated, _ => true, (leaf, held) => leaf.Candidates(held)[Math.Min(rank, leaf.Candidates(held).Count - 1)]);
                foreach (var leaf in slot.Leaves)
                    if (Equals(leaf.Read(moved), leaf.Read(stated))) wrong.Add($"{leaf.Path} at rank {rank}: {leaf.Read(moved) ?? "null"}");
            }
        }

        foreach (var line in wrong) output.WriteLine(line);
        wrong.Should().BeEmpty("a leaf moved to the value the probe theme states would make a slot that is read look unread");
        ThemeSlot.OfTheTheme().SelectMany(slot => slot.Leaves).Select(leaf => leaf.Path).Should().BeEquivalentTo(reached,
            "every member of every record is a leaf the census moves");
    }

    private static IEnumerable<string> MembersBelow(Type record, string path)
    {
        foreach (var member in ThemeSlot.MembersOf(record))
        {
            var core = Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType;
            if (ThemeSlot.IsRecord(core)) foreach (var below in MembersBelow(core, $"{path}.{member.Name}")) yield return below;
            else yield return $"{path}.{member.Name}";
        }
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

    // ---- the census's own components -------------------------------------------------------------

    private static readonly Type[] ProbeTypes =
    [
        typeof(WritesBesideItsSlot), typeof(ReadsItsSlot), typeof(ShowsWhatItIsHanded), typeof(LeavesAMemberUnread),
        typeof(BuildsAnother), typeof(ReadsInOneVariantOnly), typeof(WritesAFoundationColour), typeof(ClampsItsSlot), typeof(RefusesMostSizes),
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
        entries.Should().Contain("WritesBesideItsSlot  Box.BorderWidth  1");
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
    /// A value a component refuses (an icon is on a whitelist of four sizes) is no verdict on any look: the census finds the one
    /// member whose value it was and drops that value for it alone, so the icon's colour beside it is still asked, the member it
    /// refused is not called dead, and no other member loses a value.
    /// </summary>
    [Fact]
    public void AValueAComponentRefuses_IsFoundAndDropped_ForThatMemberAlone()
    {
        var found = Probe.Value;
        found.Refused.Should().BeEquivalentTo(["LookProbeSlot.IconSize"],
            "the refusal is the icon size's, and the other members moved with it keep every value they have");
        found.Census.Unmeasured.Should().BeEmpty("a cell that some rank could draw is measured");
        found.Unmoved.Should().Contain("RefusesMostSizes  Icon.Color  TextMuted", "the icon's colour is read from the foundation");
        found.Dead.Select(dead => dead.Leaf).Should().NotContain("LookProbeSlot.IconSize");
    }

    /// <summary>A member no component reads is named by its record, and a member read in one variant alone is not dead.</summary>
    [Fact]
    public void AMemberNoComponentReads_IsNamed_AndOneReadInOneVariantAloneIsNot()
    {
        Probe.Value.Dead.Select(dead => dead.Leaf).Should().BeEquivalentTo(["LookProbeSlot.Dead"],
            "TitleRole, Gap, Clamped and the outline's width are each read by a component of the probe");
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

    // ---- the catalog ----------------------------------------------------------------------------

    /// <summary>
    /// THE CENSUS OF THE REAL CATALOG. Every look no slot moves, every component that draws no look at all and every slot member
    /// that moves no component it styles is a line of its family's baseline with a decided reason, and every line is one the census
    /// still finds. A change that makes a component read a look from its slot leaves its line stale until the file is regenerated
    /// (<c>EQ_UPDATE_CATALOG_LOOK=1</c>, which removes and never writes).
    /// </summary>
    [Fact]
    public void EveryLook_IsMovedByItsSlot_OrIsListedWithItsReason()
    {
        var found = Catalog.Value;
        found.Census.Unmeasured.Should().BeEmpty("a cell no moved theme could draw is no verdict on its looks, and would pass as unmoved");
        var families = LookFamily.ReadAll();

        var owners = families.SelectMany(family => family.Owns.Select(name => (name, family)))
            .GroupBy(owned => owned.name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(owned => owned.family).ToList(), StringComparer.Ordinal);

        // Each key the census names, and the family that owns it.
        var named = new Dictionary<string, LookFamily?>(StringComparer.Ordinal);
        var unowned = new List<string>();
        foreach (var entry in found.Unmoved) Own(entry, entry[..entry.IndexOf("  ", StringComparison.Ordinal)]);
        foreach (var type in found.Census.Silent) Own($"{type.Name}  draws no look", type.Name);
        foreach (var (slot, leaf) in found.Dead)
            named[$"{leaf}  moves nothing"] = SlotOwner(slot, found.Census, families, owners, unowned);
        void Own(string key, string component)
        {
            if (owners.TryGetValue(component, out var owner)) named[key] = owner[0];
            else { named[key] = null; unowned.Add($"{key}  (no family owns {component})"); }
        }

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
            foreach (var family in families)
                family.Shrink(named.Where(pair => ReferenceEquals(pair.Value, family)).Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal));
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1") families = LookFamily.ReadAll();

        var listed = families.SelectMany(family => family.Lines.Values.Select(line => (line, family))).ToList();
        var failures = new Dictionary<string, List<string>>
        {
            ["a component or a slot record belongs to no family: add the component to the `# owns:` line of its customization file, or declare the record with `# slots:`"] = unowned,
            ["a line repeats one above it"] = families.SelectMany(family => family.Repeated).ToList(),
            ["a look no slot moves is no line of its family's baseline: take it from the slot (a member the component reads), or add the line BY HAND with the slice that moves it, or `kept:` and why"]
                = named.Where(pair => pair.Value is not null && !pair.Value.Lines.ContainsKey(pair.Key)).Select(pair => $"{pair.Value!.Name}: {pair.Key}  <reason>").ToList(),
            ["a line sits in a family that does not own what it names"]
                = listed.Where(item => named.TryGetValue(item.line.Key, out var owner) && owner is not null && !ReferenceEquals(owner, item.family))
                    .Select(item => $"{item.family.Name}:{item.line.Number}  {item.line.Key}").ToList(),
            [$"a line the census no longer finds: regenerate ({UpdateVariable}=1), which removes it and writes nothing"]
                = listed.Where(item => !named.ContainsKey(item.line.Key)).Select(item => $"{item.family.Name}:{item.line.Number}  {item.line.Key}").ToList(),
            ["a line's reason names no slice (`#N`) and says no `kept:` and why"]
                = listed.Where(item => !LookFamily.Decided.IsMatch(item.line.Reason))
                    .Select(item => $"{item.family.Name}:{item.line.Number}  {item.line.Key}  {item.line.Reason}").ToList(),
        };
        foreach (var (why, lines) in failures)
        {
            foreach (var line in lines.Take(400)) output.WriteLine($"{why}: {line}");
            lines.Should().BeEmpty(why);
        }
    }

    /// <summary>The family that owns a slot record: the one that declares it with <c># slots:</c>, or the one most of the components
    /// whose <c>Style</c> it is belong to.</summary>
    private static LookFamily? SlotOwner(ThemeSlot slot, LookCensus census, IReadOnlyList<LookFamily> families,
        Dictionary<string, List<LookFamily>> owners, List<string> unowned)
    {
        var declared = families.Where(family => family.Slots.Contains(slot.Record.Name)).ToList();
        if (declared.Count == 1) return declared[0];
        var styled = census.Controls.Where(control => control.Type.GetProperty("Style")?.PropertyType == slot.Record)
            .Where(control => owners.ContainsKey(control.Type.Name)).Select(control => owners[control.Type.Name][0]).ToList();
        var plurality = styled.GroupBy(family => family.Name).OrderByDescending(group => group.Count()).ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => group.First()).FirstOrDefault();
        if (declared.Count == 0 && plurality is not null) return plurality;
        unowned.Add($"{slot.Record.Name}  ({(declared.Count > 1 ? "declared by more than one family" : "no component's Style is it, and no family declares it with `# slots:`")})");
        return null;
    }
}
