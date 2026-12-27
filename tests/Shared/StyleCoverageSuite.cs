using System.Text;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Tests;

/// <summary>
/// Every member of the style vocabulary is drawn by every realizer, or stands in that realizer's baseline with the
/// reason why not (#2527). A node no realizer has heard of does not compile: <see cref="IVisualNodeVisitor{TState,TResult}"/>
/// has a method per node. A style MEMBER had nothing like it: <see cref="BoxStyle.InsetHighlight"/> was drawn by the web
/// and never by Photon until someone noticed (#1036). This is the failing test that was missing.
/// <para>
/// Each member (<see cref="StyleSurface"/>) is drawn twice on one stage (<see cref="StyleStage"/>): as the stage has it,
/// and at a sample (<see cref="StyleSample"/>). The realizer must hand its target something different for the two, or
/// the suite fails naming the member and the realizer. It does not judge whether the difference is the RIGHT drawing:
/// that is each feature's own golden. It is the floor under them.
/// </para>
/// <para>
/// One subclass per realizer, in the realizer's own test project, says what it draws on and how its output is read.
/// </para>
/// </summary>
public abstract class StyleCoverageSuite
{
    private readonly Dictionary<(StyleStage, Type, bool), string?> _references = [];

    /// <summary>The realizer's name, as a failure names it.</summary>
    protected abstract string Realizer { get; }

    /// <summary>What the realizer draws on.</summary>
    internal abstract StageMedium Medium { get; }

    /// <summary>The realizer's baseline file.</summary>
    protected abstract string BaselinePath { get; }

    /// <summary>Everything the realizer hands its target for <paramref name="part"/>, as text two drawings compare by; null
    /// when the realizer refuses the part, which draws nothing of any member.</summary>
    protected abstract string? Draw(VisualNode part);

    /// <summary>What the realizer hands its target for a change from <paramref name="from"/> to <paramref name="to"/>, at a
    /// time inside the transition the part declares. A realizer that writes a transition down rather than running it
    /// draws <paramref name="to"/>.</summary>
    protected virtual string? DrawMotion(VisualNode from, VisualNode to) => Draw(to);

    /// <summary>True when another half of the same realizer leaves <paramref name="path"/> undrawn although this half draws
    /// it: the web's twin, which shares the web's baseline, has no form of a value the server lowers.</summary>
    internal virtual bool UndrawnElsewhere(StylePath path) => false;

    /// <summary>
    /// The suite's first test: the enumeration finds what the vocabulary holds, before any realizer is asked anything.
    /// A rule that enumerated nothing could otherwise pass by asking about nothing.
    /// </summary>
    [Fact]
    public void TheEnumeration_FindsWhatTheVocabularyHolds()
    {
        var surface = StyleSurface.Instance;
        var names = surface.Paths.Select(path => path.Name).ToHashSet(StringComparer.Ordinal);

        names.Should().Contain(["BoxStyle.InsetHighlight", "BoxStyle.Blur", "BoxStyle.Background:LinearGradient.Stops[].Offset"],
            "the members the plan of #2451 names are where the suite reads them");
        foreach (var (owner, member) in new[]
                 {
                     (typeof(StyleDiff), nameof(StyleDiff.Foreground)), (typeof(TypeStyle), nameof(TypeStyle.Italic)),
                     (typeof(TextRun), nameof(TextRun.Destination)),
                 })
            Reached(surface, owner, member).Should().BeTrue($"{owner.Name}.{member} is a member of the style vocabulary");

        var unreached = StyleSurface.Roots
            .SelectMany(root => StyleSurface.MembersOf(root)
                .Where(member => !StyleSurface.IsStructural(member.PropertyType))
                .Where(member => !Reached(surface, root, member.Name))
                .Select(member => $"{root.Name}.{member.Name}"))
            .ToList();
        unreached.Should().BeEmpty("every member of the five roots is reached from the stage's box or a node of rule 3");

        foreach (var value in Enum.GetValues<GradientDirection>())
            names.Should().Contain($"BoxStyle.Background:LinearGradient.Line={value}", "every side and corner a line runs toward is asked about");
        var enumMembers = surface.Paths.Where(path => path.Value is not null)
            .GroupBy(path => path.Name[..path.Name.LastIndexOf('=')]);
        foreach (var member in enumMembers)
            member.Count().Should().Be(StyleSample.Cases(member.First().Leaf)!.Count, $"{member.Key} is asked at every value");

        foreach (var kind in typeof(Brush).Assembly.GetExportedTypes().Where(t => !t.IsAbstract && typeof(Brush).IsAssignableFrom(t)))
            names.Should().Contain(name => name.StartsWith($"BoxStyle.Background:{kind.Name}.", StringComparison.Ordinal),
                $"every kind of Brush is asked about, {kind.Name} included");

        surface.Nodes.Should().Contain([typeof(Text), typeof(Icon), typeof(Image), typeof(Vector), typeof(Drawing), typeof(Spinner)],
            "the nodes with no child are the ones rule 3 reads");
    }

    /// <summary>Every line of the baseline opens with its kind, a fence cites the issue that closes it, and a line names
    /// a member the vocabulary has.</summary>
    [Fact]
    public void TheBaseline_SaysWhyEachLineStands()
    {
        var baseline = StyleCoverageBaseline.Read(BaselinePath);
        var paths = StyleSurface.Instance.Paths;
        var offenders = new List<string>();
        foreach (var (entry, reason) in baseline.Entries)
        {
            if (StyleCoverageBaseline.KindOf(reason) is null)
                offenders.Add($"{entry}: the reason opens with `fence #N:` (and the issue that closes it), `ladder:` (and its evidence) or `unprobed:`");
            if (!paths.Any(path => StyleCoverageBaseline.Covers(entry, path.Name)))
                offenders.Add($"{entry}: names no member of the style vocabulary");
        }
        offenders.Should().BeEmpty($"{Path.GetFileName(BaselinePath)} lists what {Realizer} does not draw, each line with its kind and its reason");
    }

    /// <summary>
    /// Every member is drawn differently from the stage by this realizer, or stands in its baseline; and every line of
    /// the baseline still stands. With <c>EQ_UPDATE_STYLE_COVERAGE=1</c> the lines that no longer occur are dropped,
    /// and no line is written.
    /// </summary>
    [Fact]
    public void EveryMember_IsDrawn_OrStandsInTheBaseline()
    {
        var baseline = StyleCoverageBaseline.Read(BaselinePath);
        var undrawn = new List<StylePath>();
        var unprobed = new List<StylePath>();
        var staged = new List<StylePath>();
        foreach (var path in StyleSurface.Instance.Paths)
        {
            if (!StyleStage.Default.Stages(path.Root))
            {
                unprobed.Add(path);
                continue;
            }
            // A member a value above it refuses at every sample is one no app can write there.
            if (OwnerRefuses(path)) continue;
            staged.Add(path);
            if (!Drawn(path) || UndrawnElsewhere(path)) undrawn.Add(path);
        }

        var failures = new List<string>();
        var kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (entry, reason) in baseline.Entries)
        {
            var kind = StyleCoverageBaseline.KindOf(reason);
            if (kind == "unprobed")
            {
                if (staged.Any(path => StyleCoverageBaseline.Covers(entry, path.Name)))
                    failures.Add($"{entry}: the node has a stage now, so its members are probed: remove the line");
                else if (unprobed.Any(path => StyleCoverageBaseline.Covers(entry, path.Name))) kept.Add(entry);
                continue;
            }
            if (undrawn.Any(path => StyleCoverageBaseline.Covers(entry, path.Name))) kept.Add(entry);
            else failures.Add($"{entry}: {Realizer} draws it now: remove the line");
        }

        foreach (var path in undrawn.Where(path => !baseline.Entries.Any(pair =>
                     StyleCoverageBaseline.KindOf(pair.Value) is "fence" or "ladder" && StyleCoverageBaseline.Covers(pair.Key, path.Name))))
            failures.Add($"{path.Name}: {Realizer} draws it no differently from the stage");
        foreach (var path in unprobed.Where(path => !baseline.Entries.Any(pair =>
                     StyleCoverageBaseline.KindOf(pair.Value) == "unprobed" && StyleCoverageBaseline.Covers(pair.Key, path.Name))))
            failures.Add($"{path.Name}: the stage has no {path.Root.Name}: stage one, or write its `unprobed:` line");

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_STYLE_COVERAGE") == "1") baseline.Keep(kept);

        staged.Should().HaveCountGreaterThan(100, "the suite asks about the members it enumerates");
        string.Join(Environment.NewLine, failures).Should().BeEmpty(
            $"every member of the style vocabulary is drawn by {Realizer}, or stands in {Path.GetFileName(BaselinePath)} "
            + "with its reason; a new exception is a line written by hand, with its issue or its evidence");
    }

    /// <summary>
    /// Each staged path's probe, without drawing it: the reference it is compared with and the first sample the stage
    /// accepts, as the realizer is first asked.
    /// </summary>
    internal static IEnumerable<(StylePath Path, StyleStage Reference, object? Sample)> Probes()
    {
        foreach (var path in StyleSurface.Instance.Paths.Where(path => StyleStage.Default.Stages(path.Root) && !OwnerRefuses(path)))
        {
            var (reference, sample) = FirstProbe(path);
            yield return (path, reference, sample);
        }
    }

    /// <summary>The probe of <paramref name="path"/> as the realizer is first asked: its reference and the first sample the
    /// stage accepts.</summary>
    internal static (StyleStage Reference, object? Sample) FirstProbe(StylePath path)
    {
        var (reference, candidates) = Ask(path);
        foreach (var candidate in candidates)
            if (TryWith(reference, path, candidate) is not null)
                return (reference, candidate);
        throw new InvalidOperationException($"{path.Name}: the stage accepts none of the samples it was offered.");
    }

    /// <summary>True when the realizer draws <paramref name="path"/> at some sample the stage accepts differently from
    /// its reference.</summary>
    internal bool Drawn(StylePath path)
    {
        var (reference, candidates) = Ask(path);
        var drawn = Print(reference, path);
        var tried = 0;
        foreach (var candidate in candidates)
        {
            if (TryWith(reference, path, candidate) is not { } probe) continue;
            string? print;
            try
            {
                print = Print(probe, path);
            }
            catch (ArgumentException)
            {
                // A value its type took and the realizer refuses where it is drawn (a fluid size's floor over its
                // ceiling): no sample of the member, as one its type refused is none.
                continue;
            }
            tried++;
            // A part the realizer refuses at the sample draws nothing of the member: a refusal is not a drawing.
            if (print is not null && print != drawn) return true;
        }
        if (tried == 0)
            throw new InvalidOperationException($"{path.Name}: the stage accepts none of the samples it was offered.");
        return false;
    }

    /// <summary>
    /// The reference a path is compared with, and the samples it is asked at. A path asked at the value of an enum is
    /// compared with the stage at another value when the stage holds that value, or holds none: an unset value is the
    /// realizer's default, which may be the very value asked about (an unset role is <c>BodyL</c>).
    /// </summary>
    private static (StyleStage Reference, IEnumerable<object?> Candidates) Ask(StylePath path)
    {
        var reference = StyleStage.Default.Reference(path);
        var held = reference.Get(path);
        if (path.Value is null || (held is not null && !Equals(path.Value, held))) return (reference, StyleSample.For(path, held));
        OwnerRefusedException? owner = null;
        foreach (var other in StyleSample.Cases(path.Leaf)!.Where(value => !Equals(value, path.Value)))
            try
            {
                return (reference.With(path, other), [path.Value]);
            }
            catch (OwnerRefusedException refused)
            {
                owner = refused;
            }
            catch (ArgumentException)
            {
                // Its own refusal of this value: another may be taken.
            }
        // Every other value refused by a value above: the member is written there at this value alone (a collapsed
        // look's fill is laid and clipped at the border box, #2528), so nothing an app writes there changes a drawing.
        if (owner is not null) throw owner;
        throw new InvalidOperationException($"{path.Name}: the stage accepts no other value to compare it with.");
    }

    /// <summary>
    /// True when a value above <paramref name="path"/>'s member refuses every sample the member takes
    /// (<see cref="OwnerRefusedException"/>): <c>BoxStyle.Collapsed</c> refuses a diff that sets a border width or a
    /// fill that is not one colour. No app can write the member there, so no realizer is asked about it.
    /// </summary>
    internal static bool OwnerRefuses(StylePath path)
    {
        try
        {
            var (reference, candidates) = Ask(path);
            var refused = false;
            foreach (var candidate in candidates)
                try
                {
                    reference.With(path, candidate);
                    return false;
                }
                catch (OwnerRefusedException)
                {
                    refused = true;
                }
                catch (ArgumentException)
                {
                    // Its own refusal of this sample: another may be taken.
                }
            return refused;
        }
        catch (OwnerRefusedException)
        {
            // Refused where the stage seeds the value above it: the seed itself is refused there.
            return true;
        }
    }

    private static StyleStage? TryWith(StyleStage stage, StylePath path, object? value)
    {
        try
        {
            return stage.With(path, value);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>What the realizer draws of <paramref name="stage"/> for <paramref name="path"/>: the parts the path's root
    /// draws on, each on its own. The stage itself is drawn once per root.</summary>
    private string? Print(StyleStage stage, StylePath path)
    {
        var cached = ReferenceEquals(stage, StyleStage.Default);
        if (cached && _references.TryGetValue((stage, path.Root, path.IsMotion), out var known)) return known;
        var print = new StringBuilder();
        var parts = stage.Parts(path.Root, Medium);
        var moved = path.IsMotion ? stage.Moved().Parts(path.Root, Medium) : null;
        var refused = false;
        for (var i = 0; i < parts.Count && !refused; i++)
        {
            var part = moved is null ? Draw(parts[i].Node) : DrawMotion(parts[i].Node, moved[i].Node);
            refused = part is null;
            print.Append(parts[i].Name).Append('\n').Append(part).Append('\n');
        }
        var text = refused ? null : print.ToString();
        if (cached) _references[(stage, path.Root, path.IsMotion)] = text;
        return text;
    }

    private static bool Reached(StyleSurface surface, Type owner, string member) =>
        surface.Paths.Any(path => path.Steps.Any(step => step.Owner == owner && step.Member == member));
}
